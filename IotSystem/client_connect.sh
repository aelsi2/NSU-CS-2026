#!/bin/sh

openssl s_client -connect localhost:4443 \
  -CAfile server/server-ca.crt \
  -cert client.crt \
  -key client.key \
  -noservername \
  -quiet
