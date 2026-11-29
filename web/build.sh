#!/bin/sh
# Збирання статичного сайту на Render: адреса API береться зі змінної API_HOST
# (render.yaml передає хост сервісу ticketing-api), тож у коді немає жорстко заданих адрес
set -e
mkdir -p web/dist
cp web/index.html web/app.js web/style.css web/dist/
API="${API_HOST:-localhost:5080}"
case "$API" in http*) ;; localhost*) API="http://$API" ;; *) API="https://$API" ;; esac
echo "window.API_BASE = '$API';" > web/dist/config.js
echo "API_BASE = $API"
