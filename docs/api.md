# API Documentation

Enterprise RAG Agent REST API documentation. All endpoints are prefixed with the base URL.

**Base URL:** `http://localhost:5001`

**Content-Type:** `application/json`

---

## Table of Contents

- [Chat Endpoints](#chat-endpoints)
- [Document Endpoints](#document-endpoints)
- [Evaluation Endpoints](#evaluation-endpoints)
- [Metrics Endpoints](#metrics-endpoints)
- [Health Endpoints](#health-endpoints)
- [System Endpoints](#system-endpoints)
- [Error Handling](#error-handling)
- [Models](#models)

---

## Chat Endpoints

### Send Message

Send a message to the AI assistant and receive a response with optional Generative UI payload.

**Endpoint:** `POST /api/chat`

**Request Body:**

```json
{
  "message": "What is our refund policy?",
  "conversationId": "550e8400-e29b-41d4-a716-446655440000"
}
```

| Field | Type | Required | Description |
|-------|------|----------|-------------|
| `message` | string | Yes | The user message to process |
| `conversationId` | string | No | Existing conversation ID for context |

**Response:** `200 OK`

```json
{
  "conversationId": "550e8400-e29b-41d4-a716-446655440000",
  "message": "Based on our company policy, refunds are available within 30 days of purchase...",
  "ui": {
    "type": "cards",
    "data": {
      "items": [
        {
          "title": "30-Day Guarantee",
          "description": "Full refund within 30 days"
        }
      ]
    },
    "actions": [
      {
        "label": "View Full Policy",
        "actionType": "link",
        "value": "/policies/refund"
      }
    ]
  },
  "sources": [
    {
      "id": "doc-123",
      "title": "Refund Policy Document",
      "snippet": "...customers may request a full refund within 30 days...",
      "relevanceScore": 0.94
    }
  ],
  "metrics": {
    "tokensUsed": 450,
    "estimatedCost": 0.0045,
    "cacheHit": false,
    "retrievedDocuments": 3,
    "latencyMs": 1234.5
  }
}
```

**Error Responses:**

- `400 Bad Request` - Invalid request (empty message)
- `500 Internal Server Error` - Processing error

---

### Stream Message (SSE)

Stream a chat response token by token using Server-Sent Events.

**Endpoint:** `GET /api/chat/stream`

**Query Parameters:**

| Parameter | Type | Required | Description |
|-----------|------|----------|-------------|
| `message` | string | Yes | The user message to process |
| `conversationId` | string | No | Existing conversation ID |

**Example:**

```
GET /api/chat/stream?message=What%20is%20our%20refund%20policy?
```

**Response:** `200 OK` (Content-Type: `text/event-stream`)

```
data: {"token":"Based","isComplete":false,"finalResponse":null}

data: {"token":" on","isComplete":false,"finalResponse":null}

data: {"token":" our","isComplete":false,"finalResponse":null}

...

data: {"token":"","isComplete":true,"finalResponse":{...}}
```

**Stream Token Model:**

```json
{
  "token": "string",
  "isComplete": false,
  "finalResponse": null
}
```

When streaming completes, `isComplete` is `true` and `finalResponse` contains the full `ChatResponse`.

---

### Chat Health Check

Check the health status of the chat service.

**Endpoint:** `GET /api/chat/health`

**Response:** `200 OK`

```json
{
  "status": "Healthy",
  "serviceConfigured": true,
  "timestamp": "2024-01-15T10:30:00Z"
}
```

---

## Document Endpoints

### List All Documents

Retrieve all documents in the knowledge base.

**Endpoint:** `GET /api/documents`

**Response:** `200 OK`

```json
[
  {
    "id": "550e8400-e29b-41d4-a716-446655440000",
    "title": "Company Refund Policy",
    "fileName": "refund-policy.pdf",
    "status": "Ready",
    "chunkCount": 12,
    "createdAt": "2024-01-15T10:30:00Z"
  }
]
```

---

### Get Document by ID

Retrieve a specific document by its ID.

**Endpoint:** `GET /api/documents/{id}`

**Path Parameters:**

| Parameter | Type | Description |
|-----------|------|-------------|
| `id` | GUID | Document ID |

**Response:** `200 OK`

```json
{
  "id": "550e8400-e29b-41d4-a716-446655440000",
  "title": "Company Refund Policy",
  "fileName": "refund-policy.pdf",
  "status": "Processed",
  "chunkCount": 12,
  "createdAt": "2024-01-15T10:30:00Z",
  "updatedAt": "2024-01-15T10:35:00Z"
}
```

**Error Responses:**

- `404 Not Found` - Document not found

---

### Ingest Document

Ingest a new document into the RAG knowledge base. The document will be chunked and embedded.

**Endpoint:** `POST /api/documents/ingest`

**Request Body:**

```json
{
  "title": "Employee Handbook 2024",
  "content": "Full text content of the document...",
  "fileName": "handbook-2024.pdf"
}
```

| Field | Type | Required | Description |
|-------|------|----------|-------------|
| `title` | string | Yes | Document title |
| `content` | string | Yes | Full text content |
| `fileName` | string | No | Original file name |

**Response:** `200 OK`

```json
{
  "id": "550e8400-e29b-41d4-a716-446655440000",
  "title": "Employee Handbook 2024",
  "fileName": "handbook-2024.pdf",
  "status": "Processed",
  "chunkCount": 45,
  "createdAt": "2024-01-15T10:30:00Z",
  "updatedAt": null
}
```

**Error Responses:**

- `400 Bad Request` - Missing title or content
- `500 Internal Server Error` - Ingestion failed

---

### Delete Document

Delete a document and all its associated embeddings.

**Endpoint:** `DELETE /api/documents/{id}`

**Path Parameters:**

| Parameter | Type | Description |
|-----------|------|-------------|
| `id` | GUID | Document ID |

**Response:** `204 No Content`

**Error Responses:**

- `404 Not Found` - Document not found

---

### Search Documents

Search documents using semantic similarity.

**Endpoint:** `POST /api/documents/search`

**Request Body:**

```json
{
  "query": "vacation policy for employees",
  "topK": 5
}
```

| Field | Type | Required | Default | Description |
|-------|------|----------|---------|-------------|
| `query` | string | Yes | - | Search query |
| `topK` | int | No | 5 | Number of results to return |

**Response:** `200 OK`

```json
{
  "query": "vacation policy for employees",
  "results": [
    {
      "id": "chunk-456",
      "title": "Employee Handbook - PTO Section",
      "snippet": "...employees are entitled to 15 days of paid vacation per year...",
      "relevanceScore": 0.92
    }
  ],
  "totalResults": 1
}
```

**Error Responses:**

- `400 Bad Request` - Empty query

---

## Evaluation Endpoints

### Run Evaluation Suite

Run the full evaluation suite against ground truth test cases.

**Endpoint:** `POST /api/eval`

**Request Body:**

```json
{
  "groundTruthPath": "data/eval/ground-truth.json"
}
```

| Field | Type | Required | Description |
|-------|------|----------|-------------|
| `groundTruthPath` | string | No | Custom path to ground truth file |

**Response:** `200 OK`

```json
{
  "totalQuestions": 50,
  "passed": 42,
  "failed": 8,
  "averageGroundedness": 0.85,
  "averageRelevance": 0.88,
  "averageFaithfulness": 0.82,
  "passRate": 0.84,
  "results": [
    {
      "questionId": "q-001",
      "question": "What is the refund policy?",
      "expectedAnswer": "30-day money-back guarantee",
      "actualAnswer": "Customers can request a full refund within 30 days...",
      "groundednessScore": 0.90,
      "relevanceScore": 0.92,
      "faithfulnessScore": 0.88,
      "passed": true
    }
  ],
  "runAt": "2024-01-15T10:30:00Z",
  "duration": "00:05:23"
}
```

**Error Responses:**

- `400 Bad Request` - Invalid ground truth file
- `404 Not Found` - Ground truth file not found
- `500 Internal Server Error` - Evaluation failed

---

### Evaluate Single Response

Evaluate a single question/answer pair.

**Endpoint:** `POST /api/eval/single`

**Request Body:**

```json
{
  "question": "What is the refund policy?",
  "expectedAnswer": "30-day money-back guarantee for all products",
  "actualAnswer": "Customers can request a full refund within 30 days of purchase",
  "sources": [
    {
      "id": "doc-123",
      "title": "Refund Policy",
      "snippet": "All customers are entitled to a 30-day money-back guarantee",
      "relevanceScore": 0.95
    }
  ]
}
```

| Field | Type | Required | Description |
|-------|------|----------|-------------|
| `question` | string | Yes | The original question |
| `expectedAnswer` | string | Yes | Expected answer from ground truth |
| `actualAnswer` | string | Yes | Actual answer from RAG system |
| `sources` | array | No | Retrieved source documents |

**Response:** `200 OK`

```json
{
  "questionId": "single-eval",
  "question": "What is the refund policy?",
  "expectedAnswer": "30-day money-back guarantee for all products",
  "actualAnswer": "Customers can request a full refund within 30 days of purchase",
  "groundednessScore": 0.90,
  "relevanceScore": 0.92,
  "faithfulnessScore": 0.88,
  "passed": true
}
```

**Error Responses:**

- `400 Bad Request` - Missing required fields

---

### Get Ground Truth

Retrieve the list of ground truth test cases.

**Endpoint:** `GET /api/eval/ground-truth`

**Response:** `200 OK`

```json
[
  {
    "questionId": "q-001",
    "question": "What is our refund policy?",
    "expectedAnswer": "30-day money-back guarantee",
    "category": "policies",
    "tags": ["refund", "policy"]
  }
]
```

**Error Responses:**

- `404 Not Found` - Ground truth file not found

---

## Metrics Endpoints

### Get Cache Metrics

Get semantic cache performance metrics.

**Endpoint:** `GET /api/metrics/cache`

**Response:** `200 OK`

```json
{
  "totalQueries": 1500,
  "cacheHits": 1050,
  "cacheMisses": 450,
  "hitRate": 0.70,
  "estimatedCostSavings": 15.75
}
```

| Field | Type | Description |
|-------|------|-------------|
| `totalQueries` | long | Total queries processed |
| `cacheHits` | long | Queries served from cache |
| `cacheMisses` | long | Queries requiring LLM call |
| `hitRate` | double | Cache hit rate (0-1) |
| `estimatedCostSavings` | decimal | Estimated USD saved |

**Error Responses:**

- `503 Service Unavailable` - Cache service unavailable

---

## Health Endpoints

### Redis Health Check

Check Redis connection health.

**Endpoint:** `GET /api/health/redis`

**Response:** `200 OK`

```json
{
  "status": "Healthy",
  "isConnected": true,
  "timestamp": "2024-01-15T10:30:00Z"
}
```

**Response:** `503 Service Unavailable`

```json
{
  "status": "Unhealthy",
  "isConnected": false,
  "timestamp": "2024-01-15T10:30:00Z",
  "error": "Connection refused"
}
```

---

## System Endpoints

### System Health Check

Basic system health check.

**Endpoint:** `GET /health`

**Response:** `200 OK`

```json
{
  "status": "Healthy",
  "timestamp": "2024-01-15T10:30:00Z"
}
```

---

### API Information

Get API metadata.

**Endpoint:** `GET /api/info`

**Response:** `200 OK`

```json
{
  "name": "Enterprise RAG API",
  "version": "1.0.0",
  "description": "RAG-powered AI Operations Agent"
}
```

---

## Error Handling

All endpoints return errors in the Problem Details format (RFC 7807):

```json
{
  "type": "https://tools.ietf.org/html/rfc7807",
  "title": "Error Title",
  "status": 400,
  "detail": "Detailed error message",
  "instance": "/api/chat"
}
```

### Validation Errors

**Response:** `400 Bad Request`

```json
{
  "type": "https://tools.ietf.org/html/rfc7807",
  "title": "One or more validation errors occurred.",
  "status": 400,
  "errors": {
    "message": ["Message cannot be empty"]
  }
}
```

### HTTP Status Codes

| Code | Description |
|------|-------------|
| `200` | Success |
| `204` | Success (no content) |
| `400` | Bad Request - Invalid input |
| `404` | Not Found - Resource not found |
| `499` | Client Closed Request |
| `500` | Internal Server Error |
| `503` | Service Unavailable |

---

## Models

### ChatRequest

```typescript
interface ChatRequest {
  message: string;
  conversationId?: string;
}
```

### ChatResponse

```typescript
interface ChatResponse {
  conversationId: string;
  message: string;
  ui?: GenerativeUIPayload;
  sources: SourceDocument[];
  metrics: ChatMetrics;
}
```

### GenerativeUIPayload

```typescript
interface GenerativeUIPayload {
  type: 'chart' | 'table' | 'cards' | 'form' | 'text';
  data: unknown;
  actions?: UIAction[];
}
```

### UIAction

```typescript
interface UIAction {
  label: string;
  actionType: 'prompt' | 'link' | 'function';
  value: string;
}
```

### ChatMetrics

```typescript
interface ChatMetrics {
  tokensUsed: number;
  estimatedCost: number;
  cacheHit: boolean;
  retrievedDocuments: number;
  latencyMs: number;
}
```

### SourceDocument

```typescript
interface SourceDocument {
  id: string;
  title: string;
  snippet: string;
  relevanceScore: number;
}
```

### EvalResult

```typescript
interface EvalResult {
  questionId: string;
  question: string;
  expectedAnswer: string;
  actualAnswer: string;
  groundednessScore: number;
  relevanceScore: number;
  faithfulnessScore: number;
  passed: boolean;
}
```

### EvalSummary

```typescript
interface EvalSummary {
  totalQuestions: number;
  passed: number;
  failed: number;
  averageGroundedness: number;
  averageRelevance: number;
  averageFaithfulness: number;
  passRate: number;
  results: EvalResult[];
  runAt: string;
  duration: string;
}
```

### CacheMetrics

```typescript
interface CacheMetrics {
  totalQueries: number;
  cacheHits: number;
  cacheMisses: number;
  hitRate: number;
  estimatedCostSavings: number;
}
```

---

## OpenAPI / Swagger

Interactive API documentation is available at:

- **Swagger UI:** `http://localhost:5001/swagger`
- **OpenAPI Spec:** `http://localhost:5001/swagger/v1/swagger.json`
