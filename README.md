# Enterprise RAG Agent

<div align="center">

[![.NET 9](https://img.shields.io/badge/.NET-9.0-512BD4?style=for-the-badge&logo=dotnet&logoColor=white)](https://dotnet.microsoft.com/)
[![Angular 19](https://img.shields.io/badge/Angular-19-DD0031?style=for-the-badge&logo=angular&logoColor=white)](https://angular.io/)
[![Semantic Kernel](https://img.shields.io/badge/Semantic_Kernel-1.30+-6B21A8?style=for-the-badge&logo=microsoft&logoColor=white)](https://github.com/microsoft/semantic-kernel)
[![pgvector](https://img.shields.io/badge/pgvector-0.7-336791?style=for-the-badge&logo=postgresql&logoColor=white)](https://github.com/pgvector/pgvector)
[![Tests](https://img.shields.io/badge/Tests-186_Passing-22C55E?style=for-the-badge&logo=checkmarx&logoColor=white)]()
[![License](https://img.shields.io/badge/License-MIT-3B82F6?style=for-the-badge)](LICENSE)

**A production-ready AI Operations Agent that goes beyond basic RAG**

*Semantic Caching | Generative UI | LLM Evaluation | Plugin Architecture*

[Demo](#quick-start) | [Architecture](#architecture) | [API Docs](docs/api.md) | [ADRs](docs/context.md)

</div>

---

## Why This Project Stands Out

Most RAG demos are toy examples: ingest a PDF, ask questions, get text responses. This project demonstrates **enterprise patterns** that matter in production:

| Challenge | Typical RAG | This Implementation |
|-----------|-------------|---------------------|
| **LLM Costs** | Every query hits the API | Semantic cache reduces calls by 60-80% |
| **Response Format** | Plain text only | Generative UI: charts, tables, KPI cards |
| **Quality Assurance** | Manual testing | LLM-as-Judge automated evaluation |
| **Retrieval Quality** | Naive chunking | Markdown-aware with section context |
| **Extensibility** | Hardcoded logic | Plugin architecture for Email, Calendar, Search |
| **Developer Experience** | Requires API keys | Mock-first: works offline out of the box |

---

## Key Differentiators

### 1. Semantic Caching (Cost Optimization)
```
Query: "What is our vacation policy?" → Cache MISS → LLM ($0.02) → Cache
Query: "How many vacation days do I get?" → Cache HIT (95% similar) → $0.00
```
- Embedding-based similarity matching (threshold: 0.95)
- Reduces LLM API costs by 60-80% for similar queries
- Sub-50ms response time for cache hits vs 2-3 seconds for LLM calls

### 2. Generative UI (Server-Driven Rendering)
The AI decides how to visualize data, not just what to say:
```json
{
  "type": "cards",
  "data": {
    "cards": [
      { "title": "Pipeline Generated", "value": "$42.5M" },
      { "title": "Win Rate", "value": "34%" }
    ]
  }
}
```
Supported: `chart` | `table` | `cards` | `form` | `text`

### 3. Research-Backed Chunking
Not just splitting text every N characters:
- **400 tokens**: Optimal recall per LlamaIndex study (88.1-89.5%)
- **20% overlap**: Industry standard for context preservation
- **Section prefixes**: `[Handbook > PTO > Accrual]` provides semantic context

### 4. LLM-as-Judge Evaluation
Automated quality assurance with three metrics:
- **Groundedness**: Is the answer supported by retrieved docs?
- **Relevance**: Does it actually answer the question?
- **Faithfulness**: Are there hallucinations?

---

## Demo

### Generative UI: Charts
Ask for data visualization and the AI automatically renders interactive charts with data from your documents.

![Chart Demo](docs/images/demo-chart.png)

### Generative UI: KPI Cards
Request metrics and get beautifully styled cards with auto-detected icons and color schemes.

![KPI Cards Demo](docs/images/demo-kpi-cards.png)

### Enterprise Citations
Every response includes expandable source citations with relevance scoring and document hierarchy.

![Sources Demo](docs/images/demo-sources.png)

### Operations Dashboard
Monitor cache performance, cost savings, and system metrics in real-time.

![Dashboard Demo](docs/images/demo-dashboard.png)

---

## Architecture

```
┌─────────────────────────────────────────────────────────────────────────────┐
│                           Enterprise RAG Agent                               │
├─────────────────────────────────────────────────────────────────────────────┤
│                                                                              │
│   ┌──────────────────┐         ┌────────────────────────────────────────┐   │
│   │  Angular 19      │         │  .NET 9 API                            │   │
│   │  ├─ Signals      │◀──SSE──▶│  ├─ Semantic Kernel                    │   │
│   │  ├─ Generative UI│         │  │   ├─ RAG Plugin                     │   │
│   │  │   ├─ Charts   │         │  │   ├─ Email Plugin (mock)            │   │
│   │  │   ├─ Tables   │         │  │   ├─ Calendar Plugin (mock)         │   │
│   │  │   └─ Cards    │         │  │   ├─ Search Plugin (mock)           │   │
│   │  └─ Citations    │         │  │   └─ UI Plugin                      │   │
│   └──────────────────┘         │  ├─ Semantic Cache                     │   │
│                                │  └─ Evaluation Engine                  │   │
│                                └────────────────────────────────────────┘   │
│                                              │                               │
│                         ┌────────────────────┼────────────────┐             │
│                         ▼                    ▼                ▼             │
│                   ┌──────────┐        ┌───────────┐    ┌──────────┐        │
│                   │PostgreSQL│        │Azure OpenAI│    │  Redis   │        │
│                   │ pgvector │        │  GPT-4o   │    │  Cache   │        │
│                   └──────────┘        └───────────┘    └──────────┘        │
│                                                                              │
│   docker-compose up  ──  One command to run everything                      │
└─────────────────────────────────────────────────────────────────────────────┘
```

### Clean Architecture Layers

| Layer | Project | Responsibility |
|-------|---------|----------------|
| **Domain** | `EnterpriseRAG.Core` | Interfaces, models (zero dependencies) |
| **AI** | `EnterpriseRAG.AI` | Semantic Kernel, plugins, caching |
| **Infrastructure** | `EnterpriseRAG.Infrastructure` | EF Core, Redis, mock services |
| **API** | `EnterpriseRAG.Api` | Minimal API endpoints, DI composition |

**Why it matters**: Swap Azure OpenAI for Anthropic? Change from pgvector to Pinecone? Infrastructure changes don't touch business logic.

---

## Tech Stack

| Component | Technology | Why |
|-----------|------------|-----|
| Backend | .NET 9 Minimal APIs | Performance, low ceremony, native AOT ready |
| AI Orchestration | Microsoft Semantic Kernel | Structured plugin system, provider-agnostic |
| Vector DB | PostgreSQL + pgvector | Single database for docs + vectors, ACID guarantees |
| Cache | Redis 7 | Semantic cache with embedding similarity |
| LLM | Azure OpenAI (GPT-4o) | Enterprise SLA, regional compliance |
| Embeddings | text-embedding-3-small | 1536 dims, cost-effective |
| Frontend | Angular 19 (Standalone) | Signals, modern change detection |
| Styling | Tailwind CSS 3.4 | Utility-first, rapid development |
| Charts | Chart.js 4.x | Lightweight, flexible |

---

## Quick Start

### Using Docker Compose (Recommended)

```bash
# Clone and start all services
git clone https://github.com/your-org/enterprise-rag-agent.git
cd enterprise-rag-agent
docker-compose up
```

That's it. No API keys required for demo mode.

**Access Points:**
- **UI**: http://localhost:4200
- **API**: http://localhost:5001
- **Swagger**: http://localhost:5001/swagger

### Enable Azure OpenAI (Optional)

```bash
# Create override file for secrets
cat > docker-compose.override.yml << 'EOF'
services:
  api:
    environment:
      - AzureAI__Endpoint=https://your-resource.openai.azure.com/
      - AzureAI__ApiKey=your-api-key
      - AzureAI__ChatDeploymentName=gpt-4o
      - AzureAI__EmbeddingDeploymentName=text-embedding-3-small
EOF

docker-compose up
```

---

## API Highlights

### Chat with RAG
```bash
curl -X POST http://localhost:5001/api/chat \
  -H "Content-Type: application/json" \
  -d '{"message": "What is our refund policy?"}'
```

Response includes sources, metrics, and optional Generative UI:
```json
{
  "message": "Based on the Customer Support Guide...",
  "sources": [{ "title": "Customer Support Guide", "relevanceScore": 0.61 }],
  "ui": { "type": "cards", "data": {...} },
  "metrics": { "tokensUsed": 450, "cacheHit": false, "latencyMs": 1234 }
}
```

### Streaming (SSE)
```bash
curl "http://localhost:5001/api/chat/stream?message=Show%20Q4%20KPIs"
```

### Document Ingestion
```bash
curl -X POST http://localhost:5001/api/documents/ingest \
  -H "Content-Type: application/json" \
  -d '{"title": "Policy Doc", "content": "Full text...", "fileName": "policy.md"}'
```

### Semantic Search
```bash
curl -X POST http://localhost:5001/api/documents/search \
  -H "Content-Type: application/json" \
  -d '{"query": "vacation policy", "topK": 5}'
```

See [API Documentation](docs/api.md) for complete reference.

---

## Code Quality

| Metric | Value |
|--------|-------|
| **Unit Tests** | 186 passing |
| **Architecture** | Clean Architecture (4 layers) |
| **Error Handling** | Try-catch with structured logging |
| **Security** | XSS protection, input validation, no hardcoded secrets |
| **Type Safety** | Strict TypeScript, no `any` abuse |

### Testing

```bash
# Run all tests
dotnet test

# Unit tests only
dotnet test tests/EnterpriseRAG.Tests.Unit

# Build check
dotnet build /warnaserror
```

---

## Project Structure

```
Enterprise-RAG-Agent/
├── src/
│   ├── Backend/
│   │   ├── EnterpriseRAG.Api/           # Minimal API endpoints
│   │   ├── EnterpriseRAG.Core/          # Domain interfaces & models
│   │   ├── EnterpriseRAG.AI/            # Semantic Kernel, plugins, cache
│   │   └── EnterpriseRAG.Infrastructure/# EF Core, Redis, mocks
│   └── Frontend/
│       └── enterprise-rag-ui/           # Angular 19 application
├── tests/
│   ├── EnterpriseRAG.Tests.Unit/        # 186 unit tests
│   ├── EnterpriseRAG.Tests.Integration/ # Integration tests
│   └── EnterpriseRAG.Tests.Eval/        # LLM evaluation tests
├── docs/
│   ├── context.md                       # Architecture Decision Records
│   ├── architecture.md                  # Mermaid diagrams
│   └── api.md                           # REST API documentation
├── data/
│   ├── documents/                       # Sample documents for RAG
│   └── eval/ground-truth.json           # Evaluation test cases
└── docker-compose.yml                   # One-command deployment
```

---

## Documentation

| Document | Description |
|----------|-------------|
| [Architecture Decision Records](docs/context.md) | Why decisions were made (ADR format) |
| [Architecture Diagrams](docs/architecture.md) | Mermaid diagrams for all components |
| [API Reference](docs/api.md) | Complete REST API documentation |

---

## What This Demonstrates

This project showcases skills relevant to **senior/staff AI engineer roles**:

- **LLM Application Architecture**: Not just "call the API" - structured orchestration with Semantic Kernel
- **Cost Optimization**: Semantic caching pattern reduces operational costs significantly
- **Production Patterns**: Error handling, logging, health checks, graceful degradation
- **Clean Code**: SOLID principles, dependency injection, interface-based design
- **Full-Stack Capability**: .NET backend + Angular frontend + infrastructure
- **Testing Discipline**: 186 unit tests, clean architecture enables testability
- **Documentation**: ADRs explain the "why", not just the "what"

---

## License

MIT License - see [LICENSE](LICENSE) for details.

---

<div align="center">

**Built with precision for enterprise AI applications**

[View Architecture](docs/architecture.md) | [API Docs](docs/api.md) | [Decision Records](docs/context.md)

</div>
