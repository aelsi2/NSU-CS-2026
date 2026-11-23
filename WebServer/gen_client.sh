#!/bin/sh

mkdir -p client

openssl req -x509 -newkey rsa:4096 -days 3650 -nodes \
  -keyout client/client-ca.key -out client/client-ca.crt \
  -subj "/CN=web-server-client-ca" \
  -addext "basicConstraints=critical,CA:TRUE" \
  -addext "keyUsage=critical,keyCertSign"

openssl req -newkey rsa:2048 -nodes \
  -keyout client/client.key -out client/client.csr \
  -subj "/CN=web-server-client"

cat > client/client.ext <<EOF
basicConstraints=critical,CA:FALSE
keyUsage=critical,digitalSignature
extendedKeyUsage=critical,clientAuth
EOF

openssl x509 -req -in client/client.csr -CA client/client-ca.crt -CAkey client/client-ca.key -CAcreateserial \
  -out client/client.crt -days 365 -extfile client/client.ext

openssl pkcs12 -export -out client/client.pfx -inkey client/client.key -in client/client.crt -passout pass:

cp client/client-ca.crt client-ca.crt
cp client/client.key client.key
cp client/client.crt client.crt
