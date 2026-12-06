#!/bin/sh

openssl s_client -connect localhost:4443 \
  -CAfile server/server-ca.crt \
  -cert certs/client.crt \
  -key certs/client.key \
  -noservername \
  -quiet
