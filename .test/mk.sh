# 仮の super-hiko14.com の中身と証明書
set -e
mkdir -p web/site dist2 && cp -r .test/page/. web/site/ && cp -r .test/site/. web/site/ && cp dist/Toieba.exe dist2/toieba-app-windows.exe
for f in mac-arm64.zip mac-x64.zip linux-x64.tar.gz linux-arm64.tar.gz; do echo x > dist2/toieba-app-$f; done
python pack/version.py v1.0.0 dist2; (cd dist2 && python -m zipfile -e homepage.zip .)
sed -i "s/navigator.language/'ja'/" web/site/monooki/toieba/app.js
sed 's#https://github.com/super-hiko14/toieba/releases/download/v1.0.0/#https://super-hiko14.com/dl/#' dist2/version-toieba-windows.json > web/site/monooki/toieba-windows/version.json
mkdir -p web/site/dl && cp dist2/toieba-app-windows.exe web/site/dl/
cd web; MSYS_NO_PATHCONV=1 openssl req -x509 -newkey rsa:2048 -nodes -days 2 -keyout key.pem -out crt.pem -subj /CN=super-hiko14.com -addext subjectAltName=DNS:super-hiko14.com
certutil -addstore Root crt.pem | tail -1
printf '\r\n127.0.0.1 super-hiko14.com\r\n' >> /c/Windows/System32/drivers/etc/hosts
ipconfig //flushdns | tail -1; tail -3 /c/Windows/System32/drivers/etc/hosts; cat web/site/monooki/toieba-windows/version.json 2>/dev/null || cat site/monooki/toieba-windows/version.json
