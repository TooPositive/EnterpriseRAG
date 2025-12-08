/**
 * Chat API Request/Response models
 * Aligned with backend C# contracts
 */

export interface ChatRequest {
  message: string;
  conversationId?: string;
}

export interface ChatResponse {
  conversationId: string;
  message: string;
  ui?: GenerativeUIPayload;
  sources: SourceDocument[];
  metrics: ChatMetrics;
}

export interface GenerativeUIPayload {
  type: 'chart' | 'table' | 'cards' | 'form' | 'text';
  data: ChartData | TableData | CardData[] | FormData | string;
  actions?: UIAction[];
}

export interface UIAction {
  label: string;
  actionType: 'prompt' | 'link' | 'function';
  value: string;
}

export interface ChatMetrics {
  tokensUsed: number;
  estimatedCost: number;
  cacheHit: boolean;
  retrievedDocuments: number;
  latencyMs: number;
}

export interface SourceDocument {
  id: string;
  title: string;
  snippet: string;
  relevanceScore: number;
}

/**
 * Chart data interface for Generative UI
 */
export interface ChartData {
  chartType: 'bar' | 'line' | 'pie' | 'doughnut';
  labels: string[];
  datasets: ChartDataset[];
  title?: string;
}

export interface ChartDataset {
  label: string;
  data: number[];
  backgroundColor?: string | string[];
  borderColor?: string;
  borderWidth?: number;
}

/**
 * Table data interface for Generative UI
 */
export interface TableData {
  columns: TableColumn[];
  rows: TableRow[];
  title?: string;
}

export interface TableColumn {
  field: string;
  header: string;
  sortable?: boolean;
}

export type TableRow = Record<string, string | number | boolean>;

/**
 * Card data interface for Generative UI
 */
export interface CardData {
  title: string;
  subtitle?: string;
  value: string;
  icon?: string;
  trend?: 'up' | 'down' | 'neutral';
  trendValue?: string;
}

/**
 * Form data interface for Generative UI
 */
export interface FormData {
  title?: string;
  fields: FormField[];
  submitLabel?: string;
}

export interface FormField {
  name: string;
  label: string;
  type: 'text' | 'number' | 'email' | 'select' | 'textarea';
  placeholder?: string;
  required?: boolean;
  options?: { label: string; value: string }[];
}

/**
 * Internal chat message model for UI state
 */
export interface ChatMessage {
  id: string;
  role: 'user' | 'assistant' | 'system';
  content: string;
  timestamp: Date;
  ui?: GenerativeUIPayload;
  sources?: SourceDocument[];
  metrics?: ChatMetrics;
  isStreaming?: boolean;
}

/**
 * Conversation model
 */
export interface Conversation {
  id: string;
  title: string;
  createdAt: Date;
  updatedAt: Date;
  messages: ChatMessage[];
}

/**
 * SSE Streaming token model
 */
export interface StreamToken {
  token: string;
  isComplete: boolean;
  finalResponse?: ChatResponse;
}
