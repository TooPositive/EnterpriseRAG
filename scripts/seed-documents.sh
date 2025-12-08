#!/bin/bash

# =============================================================================
# Nexus Technologies - Document Seeding Script
# =============================================================================
# This script ingests demo documents into the RAG system via the API.
#
# Usage: ./seed-documents.sh [API_URL]
# Default API URL: http://localhost:5002
# =============================================================================

set -e

# Configuration
API_URL="${1:-http://localhost:5002}"
DOCUMENTS_DIR="$(dirname "$0")/../data/documents"
ENDPOINT="${API_URL}/api/documents/ingest"

# Colors for output
RED='\033[0;31m'
GREEN='\033[0;32m'
YELLOW='\033[1;33m'
BLUE='\033[0;34m'
NC='\033[0m' # No Color

# Counters
TOTAL=0
SUCCESS=0
FAILED=0

# =============================================================================
# Helper Functions
# =============================================================================

print_header() {
    echo ""
    echo -e "${BLUE}=============================================================================${NC}"
    echo -e "${BLUE}  Nexus Technologies - Document Seeding Script${NC}"
    echo -e "${BLUE}=============================================================================${NC}"
    echo ""
    echo -e "  API URL:      ${YELLOW}${API_URL}${NC}"
    echo -e "  Documents:    ${YELLOW}${DOCUMENTS_DIR}${NC}"
    echo -e "  Endpoint:     ${YELLOW}${ENDPOINT}${NC}"
    echo ""
}

print_footer() {
    echo ""
    echo -e "${BLUE}=============================================================================${NC}"
    echo -e "  ${GREEN}Summary${NC}"
    echo -e "${BLUE}=============================================================================${NC}"
    echo ""
    echo -e "  Total documents:    ${TOTAL}"
    echo -e "  Successful:         ${GREEN}${SUCCESS}${NC}"
    echo -e "  Failed:             ${RED}${FAILED}${NC}"
    echo ""

    if [ $FAILED -eq 0 ]; then
        echo -e "${GREEN}All documents ingested successfully!${NC}"
    else
        echo -e "${RED}Some documents failed to ingest. Check the output above for details.${NC}"
        exit 1
    fi
}

check_api() {
    echo -e "${YELLOW}Checking API availability...${NC}"

    # Try to reach the API health endpoint or base URL
    if curl -s --connect-timeout 5 "${API_URL}/health" > /dev/null 2>&1; then
        echo -e "${GREEN}API is available at ${API_URL}${NC}"
        return 0
    elif curl -s --connect-timeout 5 "${API_URL}" > /dev/null 2>&1; then
        echo -e "${GREEN}API is available at ${API_URL}${NC}"
        return 0
    else
        echo -e "${RED}Warning: Could not reach API at ${API_URL}${NC}"
        echo -e "${YELLOW}Continuing anyway - make sure the API is running.${NC}"
        return 0
    fi
}

check_dependencies() {
    # Check for curl
    if ! command -v curl &> /dev/null; then
        echo -e "${RED}Error: curl is required but not installed.${NC}"
        exit 1
    fi

    # Check for jq (optional, for better JSON handling)
    if command -v jq &> /dev/null; then
        HAS_JQ=true
    else
        HAS_JQ=false
        echo -e "${YELLOW}Note: jq not found. Using basic JSON handling.${NC}"
    fi
}

# Get document title from filename
get_title() {
    local filename="$1"
    # Remove extension and convert dashes/underscores to spaces
    local title=$(basename "$filename" .md | sed 's/[-_]/ /g')
    # Capitalize first letter of each word
    echo "$title" | awk '{for(i=1;i<=NF;i++)sub(/./,toupper(substr($i,1,1)),$i)}1'
}

# Escape string for JSON (macOS/Linux compatible)
escape_json() {
    local text="$1"
    # Use python for reliable JSON escaping (available on macOS and Linux)
    python3 -c 'import json,sys; print(json.dumps(sys.stdin.read())[1:-1])' <<< "$text"
}

# Ingest a single document
ingest_document() {
    local filepath="$1"
    local filename=$(basename "$filepath")
    local title=$(get_title "$filename")

    echo -ne "  Ingesting: ${YELLOW}${filename}${NC}... "

    # Read file content
    local content=$(cat "$filepath")

    # Escape content for JSON
    local escaped_content=$(escape_json "$content")

    # Create JSON payload
    local payload="{\"title\": \"${title}\", \"content\": \"${escaped_content}\"}"

    # Make API request
    local response
    local http_code

    # Use temporary file for response to capture both body and status code
    local temp_file=$(mktemp)

    http_code=$(curl -s -o "$temp_file" -w "%{http_code}" \
        -X POST \
        -H "Content-Type: application/json" \
        -d "$payload" \
        "${ENDPOINT}" 2>/dev/null)

    response=$(cat "$temp_file")
    rm -f "$temp_file"

    TOTAL=$((TOTAL + 1))

    # Check response
    if [ "$http_code" -ge 200 ] && [ "$http_code" -lt 300 ]; then
        echo -e "${GREEN}OK${NC} (HTTP ${http_code})"
        SUCCESS=$((SUCCESS + 1))
        return 0
    else
        echo -e "${RED}FAILED${NC} (HTTP ${http_code})"
        if [ -n "$response" ]; then
            echo -e "    ${RED}Response: ${response}${NC}"
        fi
        FAILED=$((FAILED + 1))
        return 1
    fi
}

# =============================================================================
# Main Script
# =============================================================================

main() {
    print_header

    # Check dependencies
    check_dependencies

    # Check API availability
    check_api

    echo ""
    echo -e "${BLUE}Starting document ingestion...${NC}"
    echo ""

    # Check if documents directory exists
    if [ ! -d "$DOCUMENTS_DIR" ]; then
        echo -e "${RED}Error: Documents directory not found: ${DOCUMENTS_DIR}${NC}"
        exit 1
    fi

    # Find all markdown files
    local files=$(find "$DOCUMENTS_DIR" -name "*.md" -type f | sort)

    if [ -z "$files" ]; then
        echo -e "${YELLOW}No markdown files found in ${DOCUMENTS_DIR}${NC}"
        exit 0
    fi

    # Count files
    local file_count=$(echo "$files" | wc -l | tr -d ' ')
    echo -e "  Found ${YELLOW}${file_count}${NC} document(s) to ingest"
    echo ""

    # Process each file
    while IFS= read -r file; do
        # Skip hidden files and gitkeep
        local basename=$(basename "$file")
        if [[ "$basename" == .* ]]; then
            continue
        fi

        ingest_document "$file"

        # Small delay between requests to avoid overwhelming the API
        sleep 0.5
    done <<< "$files"

    print_footer
}

# Run main function
main "$@"
