# Motor LPR (Python)

Servicio FastAPI con **OpenCV + EasyOCR** que la app .NET consulta en `http://127.0.0.1:8090`.

## Requisitos

- Python 3.10 o superior (en PATH)
- ~500 MB de espacio (EasyOCR descarga modelos la primera vez)

## Arranque rápido (Windows)

Desde la raíz del proyecto:

```powershell
.\scripts\start-lpr-engine.ps1
```

O doble clic en `scripts\start-lpr-engine.bat`.

Debe quedar en ejecución **en una terminal separada** mientras corre `dotnet run`.

## Verificar

Abrir en el navegador: http://127.0.0.1:8090/health

Respuesta esperada:

```json
{"version":"1.0.0","message":"OpenCV + EasyOCR listo"}
```

## Manual

```powershell
cd services\lpr-engine
py -3 -m venv .venv
.\.venv\Scripts\Activate.ps1
pip install -r requirements.txt
uvicorn main:app --host 127.0.0.1 --port 8090
```

## Sin motor Python

La pantalla **Escanear placa** (`/Admin/LprScan`) usa **Tesseract.js en el navegador** y envía la placa al servidor. El parqueo funciona aunque Python esté apagado; solo verá el aviso *Motor Python offline* y no usará OCR del servidor en las imágenes.

Para OCR de servidor (API `/recognize`, mayor precisión en recortes), el motor debe estar activo.

## Configuración .NET

`src/ParqueaderoInteligente.Web/appsettings.json`:

```json
"LprEngine": {
  "BaseUrl": "http://127.0.0.1:8090"
}
```
