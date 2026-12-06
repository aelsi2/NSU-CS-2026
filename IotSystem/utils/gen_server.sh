#!/bin/sh

mkdir -p server

openssl req -x509 -newkey rsa:4096 -days 3650 -nodes \
  -keyout server/server-ca.key -out server/server-ca.crt \
  -subj "/CN=web-server-ca" \
  -addext "basicConstraints=critical,CA:TRUE" \
  -addext "keyUsage=critical,keyCertSign"

openssl req -newkey rsa:2048 -nodes \
  -keyout server/server.key -out server/server.csr \
  -subj "/CN=web-server"

cat > server/server.ext <<EOF
basicConstraints=critical,CA:FALSE
keyUsage=critical,digitalSignature,keyEncipherment
extendedKeyUsage=critical,serverAuth
EOF

openssl x509 -req -in server/server.csr -CA server/server-ca.crt -CAkey server/server-ca.key -CAcreateserial \
  -out server/server.crt -days 730 -extfile server/server.ext

openssl pkcs12 -export -out server/server.pfx -inkey server/server.key -in server/server.crt -passout pass:

mkdir -p certs
cp server/server-ca.crt certs/server-ca.crt
cp server/server.pfx certs/server.pfx
