FROM python:3.13-slim
WORKDIR /app
ENV PYTHONDONTWRITEBYTECODE=1 PYTHONUNBUFFERED=1
COPY public/requirements.txt .
RUN pip install --no-cache-dir --require-hashes -r requirements.txt
COPY tidelock_service.py public/server.py ./
RUN install -d -o 65534 -g 65534 -m 0700 /data
USER 65534:65534
CMD ["python", "server.py"]
