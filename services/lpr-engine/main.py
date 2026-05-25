"""
Motor LPR — OpenCV + EasyOCR
Ejecutar: uvicorn main:app --host 127.0.0.1 --port 8090
"""
import base64
import re
from io import BytesIO

import cv2
import numpy as np
from fastapi import FastAPI, File, UploadFile
from fastapi.responses import JSONResponse

app = FastAPI(title="Parqueadero LPR Engine", version="1.0.0")

_reader = None
CAR_PATTERN = re.compile(r"^[A-Z]{3}\d{3}$")
MOTO_PATTERN = re.compile(r"^[A-Z]{3}\d{2}[A-Z]$")


def get_reader():
    global _reader
    if _reader is None:
        import easyocr
        _reader = easyocr.Reader(["en"], gpu=False)
    return _reader


def normalize_plate(text: str) -> str | None:
    if not text:
        return None
    clean = re.sub(r"[^A-Z0-9]", "", text.upper())
    for i in range(max(0, len(clean) - 5)):
        chunk = clean[i : i + 6]
        if len(chunk) == 6 and (CAR_PATTERN.match(chunk) or MOTO_PATTERN.match(chunk)):
            return chunk
    return None


def preprocess(img: np.ndarray) -> np.ndarray:
    gray = cv2.cvtColor(img, cv2.COLOR_BGR2GRAY)
    gray = cv2.bilateralFilter(gray, 11, 17, 17)
    edged = cv2.Canny(gray, 30, 200)
    contours, _ = cv2.findContours(edged, cv2.RETR_TREE, cv2.CHAIN_APPROX_SIMPLE)
    contours = sorted(contours, key=cv2.contourArea, reverse=True)[:15]
    h, w = gray.shape
    for c in contours:
        peri = cv2.arcLength(c, True)
        approx = cv2.approxPolyDP(c, 0.02 * peri, True)
        if len(approx) == 4:
            x, y, cw, ch = cv2.boundingRect(approx)
            if cw > w * 0.15 and ch > h * 0.05:
                return gray[y : y + ch, x : x + cw]
    y1, y2 = int(h * 0.25), int(h * 0.75)
    x1, x2 = int(w * 0.05), int(w * 0.95)
    return gray[y1:y2, x1:x2]


@app.get("/health")
def health():
    return {"version": "1.0.0", "message": "OpenCV + EasyOCR listo"}


@app.post("/recognize")
async def recognize(image: UploadFile = File(...)):
    try:
        data = await image.read()
        arr = np.frombuffer(data, dtype=np.uint8)
        img = cv2.imdecode(arr, cv2.IMREAD_COLOR)
        if img is None:
            return JSONResponse({"plate": None, "rawText": "", "confidence": 0}, status_code=400)

        crop = preprocess(img)
        ok, buf = cv2.imencode(".jpg", crop)
        crop_b64 = base64.b64encode(buf.tobytes()).decode("ascii") if ok else None

        reader = get_reader()
        results = reader.readtext(crop)
        raw = " ".join(r[1] for r in results).upper()
        confidences = [float(r[2]) for r in results if len(r) > 2]
        confidence = max(confidences) if confidences else 0.0
        plate = normalize_plate(raw)

        return {
            "plate": plate,
            "rawText": raw,
            "confidence": round(confidence, 4),
            "cropBase64": f"data:image/jpeg;base64,{crop_b64}" if crop_b64 else None,
        }
    except Exception as ex:
        return JSONResponse({"plate": None, "rawText": "", "confidence": 0, "error": str(ex)}, status_code=500)
