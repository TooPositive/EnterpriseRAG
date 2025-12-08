/**
 * Dashboard API models
 * Aligned with backend C# contracts
 */

/**
 * Cache metrics response from GET /api/metrics/cache
 */
export interface CacheMetrics {
  /** Total number of queries processed */
  totalQueries: number;
  /** Number of queries served from cache */
  cacheHits: number;
  /** Number of queries that required LLM call */
  cacheMisses: number;
  /** Hit rate as decimal (0.0 - 1.0) */
  hitRate: number;
  /** Estimated cost savings in dollars */
  estimatedCostSavings: number;
}
