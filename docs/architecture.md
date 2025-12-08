# Architecture Documentation

This document provides detailed architecture diagrams for the Enterprise RAG Agent system.

## System Overview

```mermaid
flowchart TB
    subgraph Client["Client Layer"]
        UI[Angular 19 Frontend]
    end

    subgraph API["API Layer"]
        EP[Minimal API Endpoints]
        SW[Swagger/OpenAPI]
    end

    subgraph AI["AI Layer"]
        CO[Chat Orchestrator]
        SK[Semantic Kernel]
        RAG[RAG Plugin]
        EP2[Email Plugin]
        CP[Calendar Plugin]
        SP[Search Plugin]
        UIP[UI Plugin]
        SC[Semantic Cache]
        ES[Evaluation Service]
    end

    subgraph Core["Domain Layer"]
        INT[Interfaces]
        MOD[Models]
    end

    subgraph Infra["Infrastructure Layer"]
        DB[(PostgreSQL + pgvector)]
        RD[(Redis Cache)]
        MS[Mock Services]
    end

    subgraph External["External Services"]
        AZ[Azure OpenAI]
    end

    UI -->|HTTP/SSE| EP
    EP --> CO
    CO --> SK
    SK --> RAG
    SK --> EP2
    SK --> CP
    SK --> SP
    SK --> UIP
    CO --> SC
    CO --> ES
    RAG --> DB
    SC --> RD
    SK --> AZ
    MS -.->|implements| INT
```

## Data Flow Diagram

```mermaid
sequenceDiagram
    participant U as User
    participant UI as Angular Frontend
    participant API as .NET API
    participant CO as Chat Orchestrator
    participant SC as Semantic Cache
    participant SK as Semantic Kernel
    participant RAG as RAG Plugin
    participant DB as PostgreSQL
    participant LLM as Azure OpenAI

    U->>UI: Enter message
    UI->>API: POST /api/chat
    API->>CO: ProcessAsync(request)

    CO->>SC: TryGetCachedAsync(query)

    alt Cache Hit
        SC-->>CO: CachedResponse
        CO-->>API: ChatResponse (cached)
    else Cache Miss
        SC-->>CO: null
        CO->>SK: InvokeAsync(prompt)
        SK->>RAG: SearchDocumentsAsync(query)
        RAG->>DB: Vector similarity search
        DB-->>RAG: Relevant chunks
        RAG-->>SK: Context documents
        SK->>LLM: Complete with context
        LLM-->>SK: Generated response
        SK-->>CO: Response + metadata
        CO->>SC: CacheAsync(query, response)
        CO-->>API: ChatResponse
    end

    API-->>UI: JSON Response
    UI-->>U: Display with Generative UI
```

## Clean Architecture Layers

```mermaid
flowchart TB
    subgraph outer["API Layer (EnterpriseRAG.Api)"]
        direction TB
        P[Program.cs]
        E[Endpoints]

        subgraph middle["AI Layer (EnterpriseRAG.AI)"]
            direction TB
            S[Services]
            PL[Plugins]
            C[Cache]

            subgraph inner["Domain Layer (EnterpriseRAG.Core)"]
                direction TB
                I[Interfaces]
                M[Models]
            end
        end

        subgraph infra["Infrastructure Layer"]
            direction TB
            PE[Persistence]
            RE[Redis]
            SV[Services]
        end
    end

    E --> S
    E --> PE
    S --> I
    S --> M
    PL --> I
    PL --> M
    C --> I
    PE --> I
    PE --> M
    RE --> I
    SV --> I

    style inner fill:#e1f5fe
    style middle fill:#fff3e0
    style infra fill:#f3e5f5
    style outer fill:#e8f5e9
```

## Project Dependencies

```mermaid
graph TD
    API[EnterpriseRAG.Api] --> Core[EnterpriseRAG.Core]
    API --> AI[EnterpriseRAG.AI]
    API --> Infra[EnterpriseRAG.Infrastructure]
    AI --> Core
    Infra --> Core

    style Core fill:#4caf50,color:#fff
    style AI fill:#2196f3,color:#fff
    style Infra fill:#9c27b0,color:#fff
    style API fill:#ff9800,color:#fff
```

**Dependency Rules:**
- `Core` has NO external dependencies (pure domain logic)
- `AI` depends only on `Core`
- `Infrastructure` depends only on `Core`
- `Api` depends on all layers (composition root)

## RAG Pipeline Architecture

```mermaid
flowchart LR
    subgraph Ingestion["Document Ingestion"]
        D[Document] --> CH[Text Chunker]
        CH --> |chunks| EM[Embedding Service]
        EM --> |vectors| VS[(Vector Store)]
    end

    subgraph Retrieval["Query Processing"]
        Q[User Query] --> QE[Query Embedding]
        QE --> SS[Similarity Search]
        VS --> SS
        SS --> |top-k chunks| CTX[Context Builder]
    end

    subgraph Generation["Response Generation"]
        CTX --> PR[Prompt Template]
        PR --> LLM[Azure OpenAI]
        LLM --> R[Response]
        R --> UI[Generative UI]
    end
```

## Semantic Cache Architecture

```mermaid
flowchart TB
    Q[Incoming Query] --> EMB[Generate Embedding]
    EMB --> SIM{Similarity Check}

    SIM -->|>= 0.95| HIT[Cache Hit]
    SIM -->|< 0.95| MISS[Cache Miss]

    HIT --> RET[Return Cached Response]
    RET --> MET[Update Metrics]

    MISS --> LLM[Call LLM]
    LLM --> STORE[Store in Cache]
    STORE --> MET

    subgraph Redis["Redis Cache"]
        CACHE[(Cached Responses)]
        METRICS[(Hit/Miss Counters)]
    end

    STORE --> CACHE
    RET --> CACHE
    MET --> METRICS
```

## Generative UI Protocol

```mermaid
flowchart LR
    subgraph Backend["Backend Decision"]
        AI[AI Response] --> AN[Content Analysis]
        AN --> DEC{UI Type Decision}
        DEC -->|numerical data| CH[chart]
        DEC -->|tabular data| TB[table]
        DEC -->|list items| CD[cards]
        DEC -->|input needed| FM[form]
        DEC -->|plain text| TX[text]
    end

    subgraph Payload["Response Payload"]
        CH --> PL[GenerativeUIPayload]
        TB --> PL
        CD --> PL
        FM --> PL
        TX --> PL
    end

    subgraph Frontend["Frontend Rendering"]
        PL --> RD[gen-ui-renderer]
        RD --> GCH[gen-chart]
        RD --> GTB[gen-table]
        RD --> GCD[gen-card]
        RD --> GFM[gen-form]
    end
```

## Evaluation Pipeline

```mermaid
flowchart TB
    GT[Ground Truth JSON] --> LOAD[Load Test Cases]
    LOAD --> LOOP[For Each Case]

    LOOP --> RAG[Query RAG System]
    RAG --> ACTUAL[Actual Answer]

    ACTUAL --> EVAL[LLM Evaluator]
    LOOP --> |expected answer| EVAL

    EVAL --> GR[Groundedness Score]
    EVAL --> RE[Relevance Score]
    EVAL --> FA[Faithfulness Score]

    GR --> AGG[Aggregate Results]
    RE --> AGG
    FA --> AGG

    AGG --> SUM[EvalSummary]
    SUM --> |pass rate| REPORT[Report]
```

## Infrastructure Components

```mermaid
flowchart TB
    subgraph Docker["Docker Compose Network"]
        subgraph FE["Frontend Container"]
            NG[Nginx]
            ANG[Angular App]
        end

        subgraph BE["API Container"]
            NET[.NET 9 Runtime]
            API[Enterprise RAG API]
        end

        subgraph DB["Database Container"]
            PG[PostgreSQL 16]
            VEC[pgvector Extension]
        end

        subgraph CACHE["Cache Container"]
            RED[Redis 7]
        end
    end

    NG --> API
    API --> PG
    API --> RED

    subgraph EXT["External"]
        AZ[Azure OpenAI]
    end

    API --> AZ
```

## Port Mapping

| Service | Internal Port | External Port |
|---------|---------------|---------------|
| Angular UI | 80 | 4200 |
| .NET API | 8080 | 5001 |
| PostgreSQL | 5432 | 5432 |
| Redis | 6379 | 6379 |

## Security Considerations

```mermaid
flowchart TB
    subgraph Security["Security Layers"]
        CORS[CORS Policy] --> API[API Endpoints]
        API --> AUTH[Auth Middleware]
        AUTH --> VAL[Input Validation]
        VAL --> BL[Business Logic]
    end

    subgraph Secrets["Secret Management"]
        ENV[Environment Variables]
        OVR[docker-compose.override.yml]
        CFG[appsettings.json]
    end

    ENV --> API
    OVR --> |local dev| ENV
    CFG --> |defaults| API
```

**Security Notes:**
- API keys stored in environment variables, not in code
- `docker-compose.override.yml` excluded from version control
- CORS configured for specific frontend origin
- Input validation on all endpoints

## Performance Optimizations

1. **Semantic Caching**: Reduces LLM calls by 60-80% for similar queries
2. **Vector Indexing**: HNSW index on pgvector for sub-second retrieval
3. **Connection Pooling**: EF Core connection pooling for database efficiency
4. **Response Streaming**: SSE reduces time-to-first-byte for chat responses
5. **Chunk Size Optimization**: 400 tokens with 80-token overlap (research-backed optimal settings)
6. **Markdown-Aware Chunking**: Preserves section hierarchy for better retrieval quality
