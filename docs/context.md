# Architecture Decision Records

> **Purpose**: Document key architectural decisions, their rationale, and trade-offs for the Enterprise RAG Agent system.

---

## ADR-001: Clean Architecture with Semantic Kernel

### Context
Building an enterprise AI system requires balancing flexibility (swapping LLM providers) with maintainability (clear boundaries between concerns).

### Decision
Adopt Clean Architecture (Onion) with four layers:

```
EnterpriseRAG.Core           → Domain models, interfaces (zero dependencies)
EnterpriseRAG.AI             → Semantic Kernel orchestration, plugins
EnterpriseRAG.Infrastructure → EF Core, Redis, external services
EnterpriseRAG.Api            → Minimal API endpoints, DI composition
```

### Rationale
- **Testability**: Core domain logic is isolated and easily unit-tested
- **Flexibility**: Infrastructure can be swapped (e.g., Azure → OpenAI → local LLM)
- **Maintainability**: Clear boundaries prevent spaghetti dependencies
- **Semantic Kernel**: Microsoft's official AI orchestration layer provides structured plugin system

### Trade-offs
- (+) Enterprise-grade separation of concerns
- (+) Easy to add new LLM providers or vector stores
- (-) More boilerplate than a simple monolith
- (-) Requires discipline to maintain layer boundaries

---

## ADR-002: pgvector for Vector Storage

### Context
RAG requires storing and searching high-dimensional embeddings. Options considered:
- Pinecone (managed, expensive)
- Qdrant (self-hosted, Rust)
- Weaviate (self-hosted, complex)
- pgvector (PostgreSQL extension)

### Decision
Use PostgreSQL with pgvector extension.

### Rationale
- **Unified Database**: Single database for documents AND embeddings
- **Transactional**: ACID guarantees for document-embedding consistency
- **Cost**: No additional managed service costs
- **Familiarity**: Teams know PostgreSQL; no learning curve
- **Performance**: HNSW index provides sub-100ms searches for 1M+ vectors

### Trade-offs
- (+) Simplified infrastructure (one database)
- (+) Transactional consistency
- (+) Cost-effective for moderate scale
- (-) Less specialized than purpose-built vector DBs
- (-) Scaling beyond 10M vectors may require sharding

---

## ADR-003: Semantic Caching with Redis

### Context
LLM API calls are expensive ($0.005-0.015/1K tokens) and slow (1-3 seconds). Similar questions often have similar answers.

### Decision
Implement semantic caching using Redis with embedding-based similarity matching.

### Rationale
- **Cost Reduction**: 60-80% reduction in LLM calls for repeated/similar queries
- **Latency**: Cache hits return in <50ms vs 2000ms for LLM calls
- **Semantic Matching**: Uses cosine similarity (threshold: 0.95) to find semantically similar cached queries

### Implementation
```
Query → Embed → Check Redis (cosine similarity ≥ 0.95) → Hit? Return cached : Call LLM → Cache
```

### Trade-offs
- (+) Significant cost savings
- (+) Improved latency for repeat queries
- (-) Cache invalidation complexity when documents change
- (-) Storage overhead for embeddings

---

## ADR-004: Generative UI (Server-Driven)

### Context
Traditional chatbots return plain text. Enterprise users need data visualization, tables, and interactive elements.

### Decision
Implement server-driven UI where the backend dictates component rendering:

```typescript
interface GenerativeUIPayload {
  type: 'chart' | 'table' | 'cards' | 'form' | 'text';
  data: unknown;
  actions?: UIAction[];
}
```

### Rationale
- **Intelligence at Edge**: AI decides the best visualization for data
- **Consistency**: UI rendering logic centralized in backend
- **Flexibility**: New UI types can be added without frontend changes
- **Enterprise UX**: Charts, tables, KPI cards instead of walls of text

### Supported Components
| Type | Use Case | Example |
|------|----------|---------|
| `chart` | Trends, comparisons | Revenue by quarter |
| `table` | Tabular data | Employee list |
| `cards` | KPIs, metrics | Sales performance |
| `form` | User input | Approval workflow |
| `text` | Markdown content | Policy excerpts |

---

## ADR-005: LLM-as-Judge Evaluation

### Context
RAG systems can hallucinate or return irrelevant information. Manual evaluation doesn't scale.

### Decision
Implement automated evaluation using LLM-as-Judge pattern with three metrics:
- **Groundedness**: Is the answer supported by retrieved documents?
- **Relevance**: Does the answer address the question?
- **Faithfulness**: Are there hallucinations not in source docs?

### Implementation
```json
{
  "groundednessScore": 0.85,
  "relevanceScore": 0.90,
  "faithfulnessScore": 0.88,
  "passed": true  // All scores ≥ 0.7
}
```

### Rationale
- **Scalability**: Evaluate hundreds of test cases automatically
- **Consistency**: Objective scoring vs subjective human review
- **CI/CD Integration**: Can gate deployments on evaluation scores

---

## ADR-006: Markdown-Aware Chunking

### Context
Naive text splitting (e.g., every 500 chars) loses semantic context. A chunk like "30 days" means nothing without its section header.

### Decision
Implement markdown-aware chunking that preserves section hierarchy:

```
Chunk: "[Employee Handbook > PTO > Accrual] Employees accrue 1.5 days per month..."
```

### Parameters (Research-Backed)
| Parameter | Value | Rationale |
|-----------|-------|-----------|
| Chunk size | 400 tokens | Optimal recall per LlamaIndex study |
| Overlap | 80 tokens (20%) | Industry standard for context preservation |
| Splitting | Sentence boundaries | Preserves semantic coherence |

### Rationale
- **Context Preservation**: Section headers provide semantic context to embeddings
- **Retrieval Quality**: Improves relevance scores by 15-20%
- **Optimal Size**: 400 tokens balances context vs precision

---

## ADR-007: Mock-First Development

### Context
External services (Email, Calendar, Azure AI) require credentials and network access. Local development should work offline.

### Decision
All external integrations have interface + mock implementation:

```csharp
public interface IEmailService { Task<EmailResult> SendAsync(...); }
public class MockEmailService : IEmailService { /* returns success */ }
public class SmtpEmailService : IEmailService { /* real implementation */ }
```

### Rationale
- **Developer Experience**: `docker-compose up` works without API keys
- **Testing**: Unit tests don't require external services
- **Demo-Ready**: Showcase functionality without live integrations
- **Graceful Degradation**: System works in mock mode when services unavailable

---

## ADR-008: SSE for Response Streaming

### Context
LLM responses take 2-5 seconds. Users expect real-time feedback.

### Decision
Use Server-Sent Events (SSE) for token-by-token streaming.

### Rationale
- **UX**: Users see response forming in real-time
- **Time to First Token**: ~200ms vs 3000ms for full response
- **Simplicity**: SSE is simpler than WebSockets for one-way streaming
- **Browser Support**: Native EventSource API, no libraries needed

### Protocol
```
GET /api/chat/stream?message=...
Content-Type: text/event-stream

data: {"token":"Based","isComplete":false}
data: {"token":" on","isComplete":false}
...
data: {"token":"","isComplete":true,"finalResponse":{...}}
data: [DONE]
```

---

## Technology Stack Summary

| Component | Choice | Version | Rationale |
|-----------|--------|---------|-----------|
| Backend | .NET Minimal APIs | 9.0 | Performance, minimal ceremony |
| AI Orchestration | Semantic Kernel | 1.30+ | Microsoft's AI SDK, plugin system |
| Vector DB | PostgreSQL + pgvector | 16 + 0.7 | Unified database, ACID |
| Cache | Redis | 7.x | Fast, proven, semantic cache |
| LLM | Azure OpenAI (GPT-4o) | Latest | Enterprise-grade, SLA |
| Embeddings | text-embedding-3-small | Latest | Cost-effective, 1536 dims |
| Frontend | Angular Standalone | 19 | Signals, modern patterns |
| UI Framework | Tailwind CSS | 3.4 | Utility-first, rapid development |
| Charts | Chart.js | 4.x | Lightweight, flexible |
| Containers | Docker Compose | v2 | Single-command deployment |

---

## Quality Attributes

| Attribute | Target | Implementation |
|-----------|--------|----------------|
| **Reliability** | 99.9% uptime | Health checks, graceful degradation |
| **Performance** | <100ms cache hits | Redis semantic cache |
| **Scalability** | 1M+ vectors | pgvector HNSW index |
| **Security** | No secrets in code | Environment variables, .gitignore |
| **Testability** | >80% coverage | 186 unit tests, clean architecture |
| **Observability** | Full metrics | Token usage, cost tracking, latency |
