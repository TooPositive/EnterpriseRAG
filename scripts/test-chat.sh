#!/bin/bash
# Test RAG Chat endpoint

API_URL="${1:-http://localhost:5002}"
MESSAGE="${2:-How many days of PTO do employees with 5 years of service receive?}"

echo "Testing RAG Chat..."
echo "Question: $MESSAGE"
echo ""

curl -s -X POST "${API_URL}/api/chat" \
  -H "Content-Type: application/json" \
  -d "{\"message\":\"${MESSAGE}\"}" | python3 -m json.tool

echo ""
