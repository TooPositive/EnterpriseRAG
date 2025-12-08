-- Enable pgvector extension for vector similarity search
-- Tables are managed by EF Core migrations
CREATE EXTENSION IF NOT EXISTS vector;

-- Grant permissions
GRANT ALL ON SCHEMA public TO rag;

-- Verify extension is installed
SELECT extname, extversion FROM pg_extension WHERE extname = 'vector';
