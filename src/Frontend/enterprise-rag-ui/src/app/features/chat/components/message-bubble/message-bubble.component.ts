import { Component, input, output, computed } from '@angular/core';
import { CommonModule, DatePipe } from '@angular/common';
import { ChatMessage, UIAction } from '../../../../core/models';
import { GenUiRendererComponent } from '../../../../shared/generative-ui/gen-ui-renderer.component';

/**
 * Message Bubble Component
 *
 * Displays a single chat message with:
 * - User/assistant styling differentiation
 * - Streaming text animation
 * - Source documents expansion
 * - Metrics display (tokens, latency, cache)
 * - Generative UI rendering for assistant messages
 */
@Component({
  selector: 'app-message-bubble',
  standalone: true,
  imports: [CommonModule, DatePipe, GenUiRendererComponent],
  template: `
    <div
      class="flex w-full"
      [class.justify-end]="isUser()"
      [class.justify-start]="!isUser()"
    >
      <div class="flex flex-col max-w-[85%]" [class.items-end]="isUser()">
        <!-- Message Bubble -->
        <div
          class="rounded-2xl px-4 py-3 shadow-sm animate-slide-up"
          [class.bg-primary-500]="isUser()"
          [class.text-white]="isUser()"
          [class.bg-white]="!isUser()"
          [class.dark:bg-secondary-800]="!isUser()"
          [class.border]="!isUser()"
          [class.border-secondary-200]="!isUser()"
          [class.dark:border-secondary-700]="!isUser()"
          [class.rounded-br-md]="isUser()"
          [class.rounded-bl-md]="!isUser()"
        >
          <!-- Content -->
          <div class="break-words">
            @if (message().isStreaming && !message().content) {
              <div class="typing-indicator">
                <span></span>
                <span></span>
                <span></span>
              </div>
            } @else {
              <span class="streaming-text" [innerHTML]="formatContent(message().content)"></span>
            }
          </div>

          <!-- Streaming cursor indicator -->
          @if (message().isStreaming && message().content) {
            <span class="inline-block w-0.5 h-5 ml-0.5 bg-current animate-blink align-text-bottom"></span>
          }
        </div>

        <!-- Timestamp -->
        <div class="text-xs text-secondary-400 mt-1 px-1">
          {{ message().timestamp | date:'shortTime' }}
          @if (message().isStreaming) {
            <span class="ml-1 text-primary-500 animate-pulse">streaming...</span>
          }
        </div>

        <!-- Generative UI (for assistant messages with UI payloads) -->
        @if (!isUser() && message().ui && !message().isStreaming) {
          <div class="w-full mt-2">
            <app-gen-ui-renderer
              [payload]="message().ui!"
              (actionClick)="onActionClick($event)"
            />
          </div>
        }

        <!-- Sources (for assistant messages) -->
        @if (!isUser() && hasSources() && !message().isStreaming) {
          <div class="mt-3 w-full">
            <button
              class="text-xs text-secondary-500 hover:text-primary-500 flex items-center gap-1 transition-colors"
              (click)="toggleSources()"
            >
              <svg class="w-4 h-4" fill="none" stroke="currentColor" viewBox="0 0 24 24">
                <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2"
                      d="M9 12h6m-6 4h6m2 5H7a2 2 0 01-2-2V5a2 2 0 012-2h5.586a1 1 0 01.707.293l5.414 5.414a1 1 0 01.293.707V19a2 2 0 01-2 2z" />
              </svg>
              {{ message().sources!.length }} source{{ message().sources!.length > 1 ? 's' : '' }}
              <svg
                class="w-3 h-3 transition-transform duration-200"
                [class.rotate-180]="showSources"
                fill="none" stroke="currentColor" viewBox="0 0 24 24"
              >
                <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M19 9l-7 7-7-7" />
              </svg>
            </button>

            @if (showSources) {
              <div class="sources-container animate-fade-in">
                @for (source of message().sources; track source.id; let i = $index; let first = $first) {
                  <div class="source-item" [class.top-result]="first">
                    <!-- Left accent -->
                    <div class="source-accent" [class]="getRelevanceClass(source.relevanceScore)"></div>

                    <div class="source-content">
                      <!-- Header row -->
                      <div class="source-header">
                        <div class="source-info">
                          <div class="source-title-row">
                            @if (first) {
                              <span class="top-badge">Top Result</span>
                            }
                            <span class="source-title">{{ source.title }}</span>
                          </div>
                          @if (getDocumentPath(source.snippet); as path) {
                            <div class="source-path">
                              <svg class="w-3 h-3" fill="none" stroke="currentColor" viewBox="0 0 24 24">
                                <path stroke-linecap="round" stroke-linejoin="round" stroke-width="1.5"
                                      d="M3 7v10a2 2 0 002 2h14a2 2 0 002-2V9a2 2 0 00-2-2h-6l-2-2H5a2 2 0 00-2 2z"/>
                              </svg>
                              <span>{{ path }}</span>
                            </div>
                          }
                        </div>
                        <div class="relevance-indicator" [class]="getRelevanceClass(source.relevanceScore)">
                          {{ getRelevanceLabel(source.relevanceScore) }}
                        </div>
                      </div>

                      <!-- Snippet (only if meaningful) -->
                      @if (isSnippetMeaningful(source.snippet, source.title)) {
                        <div class="source-snippet" [class.expanded]="isSourceExpanded(i)">
                          @if (isSourceExpanded(i)) {
                            <p [innerHTML]="getFullSnippet(source.snippet)"></p>
                          } @else {
                            <p>{{ getCleanSnippet(source.snippet) }}</p>
                          }
                        </div>

                        <!-- Expand button (only if there's more content) -->
                        @if (hasMoreContent(source.snippet)) {
                          <div class="source-footer">
                            <button class="expand-btn" (click)="$event.stopPropagation(); toggleSourceExpand(i)">
                              {{ isSourceExpanded(i) ? 'Collapse' : 'Expand' }}
                              <svg class="w-3 h-3" [class.rotate-180]="isSourceExpanded(i)"
                                   fill="none" stroke="currentColor" viewBox="0 0 24 24">
                                <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M19 9l-7 7-7-7"/>
                              </svg>
                            </button>
                          </div>
                        }
                      } @else {
                        <div class="source-hint">
                          Section header from document
                        </div>
                      }
                    </div>
                  </div>
                }
              </div>
            }
          </div>
        }

        <!-- Metrics (for assistant messages) -->
        @if (!isUser() && hasMetrics() && !message().isStreaming) {
          <div class="mt-2 flex flex-wrap gap-3 text-xs text-secondary-400">
            <span class="flex items-center gap-1" title="Tokens used">
              <svg class="w-3.5 h-3.5" fill="none" stroke="currentColor" viewBox="0 0 24 24">
                <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2"
                      d="M7 20l4-16m2 16l4-16M6 9h14M4 15h14" />
              </svg>
              {{ message().metrics!.tokensUsed.toLocaleString() }} tokens
            </span>
            <span class="flex items-center gap-1" title="Latency">
              <svg class="w-3.5 h-3.5" fill="none" stroke="currentColor" viewBox="0 0 24 24">
                <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2"
                      d="M12 8v4l3 3m6-3a9 9 0 11-18 0 9 9 0 0118 0z" />
              </svg>
              {{ message().metrics!.latencyMs.toFixed(0) }}ms
            </span>
            @if (message().metrics!.retrievedDocuments > 0) {
              <span class="flex items-center gap-1" title="Retrieved documents">
                <svg class="w-3.5 h-3.5" fill="none" stroke="currentColor" viewBox="0 0 24 24">
                  <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2"
                        d="M19 11H5m14 0a2 2 0 012 2v6a2 2 0 01-2 2H5a2 2 0 01-2-2v-6a2 2 0 012-2m14 0V9a2 2 0 00-2-2M5 11V9a2 2 0 012-2m0 0V5a2 2 0 012-2h6a2 2 0 012 2v2M7 7h10" />
                </svg>
                {{ message().metrics!.retrievedDocuments }} docs
              </span>
            }
            @if (message().metrics!.cacheHit) {
              <span class="flex items-center gap-1 text-green-500" title="Cache hit">
                <svg class="w-3.5 h-3.5" fill="none" stroke="currentColor" viewBox="0 0 24 24">
                  <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2"
                        d="M13 10V3L4 14h7v7l9-11h-7z" />
                </svg>
                cached
              </span>
            }
            @if (message().metrics!.estimatedCost > 0) {
              <span class="flex items-center gap-1" title="Estimated cost">
                <svg class="w-3.5 h-3.5" fill="none" stroke="currentColor" viewBox="0 0 24 24">
                  <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2"
                        d="M12 8c-1.657 0-3 .895-3 2s1.343 2 3 2 3 .895 3 2-1.343 2-3 2m0-8c1.11 0 2.08.402 2.599 1M12 8V7m0 1v8m0 0v1m0-1c-1.11 0-2.08-.402-2.599-1M21 12a9 9 0 11-18 0 9 9 0 0118 0z" />
                </svg>
                {{ formatCost(message().metrics!.estimatedCost) }}
              </span>
            }
          </div>
        }

        <!-- Actions -->
        @if (!isUser() && !message().isStreaming) {
          <div class="mt-2 flex gap-2">
            <button
              class="p-1.5 rounded-lg hover:bg-secondary-100 dark:hover:bg-secondary-700 text-secondary-400 hover:text-secondary-600 dark:hover:text-secondary-300 transition-colors"
              title="Copy message"
              (click)="copyMessage()"
            >
              @if (showCopiedState) {
                <svg class="w-4 h-4 text-green-500" fill="none" stroke="currentColor" viewBox="0 0 24 24">
                  <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M5 13l4 4L19 7" />
                </svg>
              } @else {
                <svg class="w-4 h-4" fill="none" stroke="currentColor" viewBox="0 0 24 24">
                  <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2"
                        d="M8 16H6a2 2 0 01-2-2V6a2 2 0 012-2h8a2 2 0 012 2v2m-6 12h8a2 2 0 002-2v-8a2 2 0 00-2-2h-8a2 2 0 00-2 2v8a2 2 0 002 2z" />
                </svg>
              }
            </button>
          </div>
        }
      </div>
    </div>
  `,
  styles: [`
    .typing-indicator {
      display: flex;
      gap: 4px;
      padding: 4px 0;
    }

    .typing-indicator span {
      width: 8px;
      height: 8px;
      border-radius: 50%;
      background-color: currentColor;
      opacity: 0.6;
      animation: bounce 1.4s infinite ease-in-out both;
    }

    .typing-indicator span:nth-child(1) {
      animation-delay: -0.32s;
    }

    .typing-indicator span:nth-child(2) {
      animation-delay: -0.16s;
    }

    @keyframes bounce {
      0%, 80%, 100% {
        transform: scale(0);
      }
      40% {
        transform: scale(1);
      }
    }

    @keyframes blink {
      0%, 50% {
        opacity: 1;
      }
      51%, 100% {
        opacity: 0;
      }
    }

    .animate-blink {
      animation: blink 1s infinite;
    }

    .line-clamp-2 {
      display: -webkit-box;
      -webkit-line-clamp: 2;
      -webkit-box-orient: vertical;
      overflow: hidden;
    }

    .streaming-text {
      /* Smooth text rendering during streaming */
      will-change: contents;
    }

    /* Enterprise Citation Styles */
    .sources-container {
      @apply mt-3 space-y-2;
    }

    .source-item {
      @apply relative flex rounded-lg overflow-hidden cursor-pointer;
      @apply bg-white dark:bg-secondary-800/40;
      @apply border border-secondary-200/80 dark:border-secondary-700/50;
      @apply hover:border-secondary-300 dark:hover:border-secondary-600;
      @apply hover:shadow-sm;
      @apply transition-all duration-200;
    }

    .source-item.top-result {
      @apply border-emerald-200 dark:border-emerald-800/50;
      @apply bg-emerald-50/30 dark:bg-emerald-900/10;
    }

    .source-accent {
      @apply w-1 flex-shrink-0;
    }

    .source-accent.relevance-high {
      @apply bg-emerald-500;
    }

    .source-accent.relevance-medium {
      @apply bg-amber-400;
    }

    .source-accent.relevance-low {
      @apply bg-secondary-300 dark:bg-secondary-600;
    }

    .source-content {
      @apply flex-1 py-2.5 px-3 min-w-0;
    }

    .source-header {
      @apply flex items-start justify-between gap-3;
    }

    .source-info {
      @apply min-w-0 flex-1;
    }

    .source-title-row {
      @apply flex items-center gap-2 flex-wrap;
    }

    .top-badge {
      @apply text-[10px] font-semibold uppercase tracking-wide;
      @apply px-1.5 py-0.5 rounded;
      @apply bg-emerald-100 dark:bg-emerald-900/40 text-emerald-700 dark:text-emerald-400;
    }

    .source-title {
      @apply text-sm font-medium text-secondary-800 dark:text-secondary-200;
    }

    .source-path {
      @apply flex items-center gap-1.5 mt-1 text-xs text-secondary-400 dark:text-secondary-500;
    }

    .relevance-indicator {
      @apply text-[11px] font-medium px-2 py-0.5 rounded-full flex-shrink-0;
    }

    .relevance-indicator.relevance-high {
      @apply bg-emerald-100 dark:bg-emerald-900/30 text-emerald-700 dark:text-emerald-400;
    }

    .relevance-indicator.relevance-medium {
      @apply bg-amber-100 dark:bg-amber-900/30 text-amber-700 dark:text-amber-400;
    }

    .relevance-indicator.relevance-low {
      @apply bg-secondary-100 dark:bg-secondary-700 text-secondary-500 dark:text-secondary-400;
    }

    .source-snippet {
      @apply mt-2 text-[13px] leading-relaxed text-secondary-600 dark:text-secondary-400;
      @apply line-clamp-2;
      @apply transition-all duration-200;
    }

    .source-snippet.expanded {
      @apply line-clamp-none;
    }

    .source-snippet p {
      @apply m-0;
    }

    .source-footer {
      @apply mt-2 flex items-center;
    }

    .expand-btn {
      @apply text-xs text-secondary-400 hover:text-primary-500 dark:hover:text-primary-400;
      @apply flex items-center gap-1;
      @apply transition-colors duration-150;
    }

    .expand-btn svg {
      @apply transition-transform duration-200;
    }

    .source-hint {
      @apply mt-2 text-xs text-secondary-400 dark:text-secondary-500 italic;
    }

    .snippet-row {
      @apply py-1.5 border-b border-secondary-100 dark:border-secondary-700/50 last:border-0;
      @apply text-[13px] leading-relaxed;
    }

    .snippet-row strong {
      @apply font-medium text-secondary-700 dark:text-secondary-300;
    }
  `]
})
export class MessageBubbleComponent {
  message = input.required<ChatMessage>();

  messageCopied = output<void>();
  actionClicked = output<UIAction>();

  showSources = false;
  showCopiedState = false;
  expandedSources: number[] = [];

  isUser = computed(() => this.message().role === 'user');
  hasSources = computed(() => (this.message().sources?.length ?? 0) > 0);
  hasMetrics = computed(() => this.message().metrics !== undefined);

  toggleSources(): void {
    this.showSources = !this.showSources;
    if (!this.showSources) {
      this.expandedSources = [];
    }
  }

  toggleSourceExpand(index: number): void {
    const idx = this.expandedSources.indexOf(index);
    if (idx >= 0) {
      this.expandedSources = this.expandedSources.filter(i => i !== index);
    } else {
      this.expandedSources = [...this.expandedSources, index];
    }
  }

  isSourceExpanded(index: number): boolean {
    return this.expandedSources.includes(index);
  }

  copyMessage(): void {
    navigator.clipboard.writeText(this.message().content).then(() => {
      this.showCopiedState = true;
      this.messageCopied.emit();

      // Reset copied state after 2 seconds
      setTimeout(() => {
        this.showCopiedState = false;
      }, 2000);
    });
  }

  onActionClick(action: UIAction): void {
    this.actionClicked.emit(action);
  }

  formatCost(cost: number): string {
    return '$' + cost.toFixed(4);
  }

  /**
   * Format message content with basic markdown support
   * Converts *text* and **text** to styled HTML
   */
  formatContent(content: string): string {
    if (!content) return '';

    let formatted = content
      // Escape HTML first to prevent XSS
      .replace(/&/g, '&amp;')
      .replace(/</g, '&lt;')
      .replace(/>/g, '&gt;')
      // Convert **bold** (do this before single *)
      .replace(/\*\*([^*]+)\*\*/g, '<strong>$1</strong>')
      // Convert *italic/emphasis* to bold for better visibility
      .replace(/\*([^*]+)\*/g, '<strong>$1</strong>')
      // Convert `code`
      .replace(/`([^`]+)`/g, '<code class="px-1 py-0.5 bg-secondary-100 dark:bg-secondary-700 rounded text-sm">$1</code>')
      // Preserve line breaks
      .replace(/\n/g, '<br>');

    return formatted;
  }

  /**
   * Extract the document path from the snippet (e.g., "Report > Section > Subsection")
   */
  getDocumentPath(snippet: string): string | null {
    const match = snippet.match(/^\[([^\]]+)\]/);
    if (match) {
      // Convert "Doc > Section > Subsection" to cleaner format
      return match[1].split(' > ').slice(1).join(' › ') || null;
    }
    return null;
  }

  /**
   * Remove the document path prefix from the snippet and clean formatting
   */
  getCleanSnippet(snippet: string): string {
    // Remove [Document > Path] prefix
    let clean = snippet.replace(/^\[[^\]]+\]\s*/, '');
    // Remove markdown bold/italic
    clean = clean.replace(/\*\*([^*]+)\*\*/g, '$1');
    clean = clean.replace(/\*([^*]+)\*/g, '$1');
    // Remove ### headers
    clean = clean.replace(/#{1,6}\s*/g, '');
    // Remove --- separators
    clean = clean.replace(/---+/g, '');

    // Better table handling: extract key-value pairs
    if (clean.includes('|')) {
      // Extract all rows
      const lines = clean.split(/[\n\r]+/).filter(l => l.includes('|'));
      const dataRows: string[][] = [];
      let headers: string[] = [];

      for (const line of lines) {
        // Skip separator rows (|---|---|)
        if (/^\s*\|[-:\s|]+\|\s*$/.test(line)) continue;

        const cells = line.split('|').map(c => c.trim()).filter(c => c);
        if (cells.length >= 2) {
          if (headers.length === 0) {
            headers = cells;
          } else {
            dataRows.push(cells);
          }
        }
      }

      // Format as "Header1: Value1, Header2: Value2" for first data row
      if (dataRows.length > 0 && headers.length > 0) {
        const pairs: string[] = [];
        const row = dataRows[0];
        for (let i = 0; i < Math.min(headers.length, row.length, 3); i++) {
          pairs.push(`${headers[i]}: ${row[i]}`);
        }
        const summary = pairs.join(' • ');
        if (dataRows.length > 1) {
          clean = `${summary} (+${dataRows.length - 1} more)`;
        } else {
          clean = summary;
        }
      } else {
        // Fallback: just clean up pipes
        clean = clean.replace(/\|/g, ' • ').replace(/\s+•\s+/g, ' • ');
      }
    }

    // Clean up extra whitespace
    clean = clean.replace(/\s+/g, ' ').trim();
    return clean;
  }

  /**
   * Escape HTML to prevent XSS
   */
  private escapeHtml(text: string): string {
    return text
      .replace(/&/g, '&amp;')
      .replace(/</g, '&lt;')
      .replace(/>/g, '&gt;')
      .replace(/"/g, '&quot;')
      .replace(/'/g, '&#039;');
  }

  /**
   * Get fully formatted snippet for expanded view
   */
  getFullSnippet(snippet: string): string {
    // Remove [Document > Path] prefix
    let clean = snippet.replace(/^\[[^\]]+\]\s*/, '');
    // Remove markdown bold/italic
    clean = clean.replace(/\*\*([^*]+)\*\*/g, '$1');
    clean = clean.replace(/\*([^*]+)\*/g, '$1');
    // Remove ### headers
    clean = clean.replace(/#{1,6}\s*/g, '');
    // Remove --- separators
    clean = clean.replace(/---+/g, '');

    // Format tables nicely for full view
    if (clean.includes('|')) {
      const lines = clean.split(/[\n\r]+/).filter(l => l.includes('|'));
      const dataRows: string[][] = [];
      let headers: string[] = [];

      for (const line of lines) {
        if (/^\s*\|[-:\s|]+\|\s*$/.test(line)) continue;
        const cells = line.split('|').map(c => c.trim()).filter(c => c);
        if (cells.length >= 2) {
          if (headers.length === 0) {
            headers = cells;
          } else {
            dataRows.push(cells);
          }
        }
      }

      // Format all rows as list items (escape all user content)
      if (dataRows.length > 0 && headers.length > 0) {
        const formattedRows = dataRows.map(row => {
          const pairs: string[] = [];
          for (let i = 0; i < Math.min(headers.length, row.length); i++) {
            pairs.push(`<strong>${this.escapeHtml(headers[i])}:</strong> ${this.escapeHtml(row[i])}`);
          }
          return `<div class="snippet-row">${pairs.join(' • ')}</div>`;
        });
        return formattedRows.join('');
      }
    }

    // For non-table content, escape and return
    return this.escapeHtml(clean.replace(/\s+/g, ' ').trim());
  }

  /**
   * Check if snippet has more content that can be expanded
   */
  hasMoreContent(snippet: string): boolean {
    // Check for table with multiple rows
    if (snippet.includes('|')) {
      const lines = snippet.split(/[\n\r]+/).filter(l => l.includes('|'));
      let dataRowCount = 0;
      let hasHeader = false;

      for (const line of lines) {
        if (/^\s*\|[-:\s|]+\|\s*$/.test(line)) continue;
        const cells = line.split('|').map(c => c.trim()).filter(c => c);
        if (cells.length >= 2) {
          if (!hasHeader) {
            hasHeader = true;
          } else {
            dataRowCount++;
          }
        }
      }
      return dataRowCount > 1;
    }

    // For non-tables, check if content is long
    const clean = this.getCleanSnippet(snippet);
    return clean.length > 150;
  }

  /**
   * Check if snippet is meaningful or just repeating the header
   */
  isSnippetMeaningful(snippet: string, title: string): boolean {
    const clean = this.getCleanSnippet(snippet);
    // Check if snippet is too short or just repeats the title/path
    if (clean.length < 30) return false;
    if (clean.toLowerCase() === title.toLowerCase()) return false;
    // Check if it's just a section header
    const path = this.getDocumentPath(snippet);
    if (path && clean.toLowerCase().includes(path.toLowerCase().split(' › ').pop() || '')) {
      if (clean.length < 50) return false;
    }
    return true;
  }

  /**
   * Get CSS class based on relevance score
   */
  getRelevanceClass(score: number): string {
    if (score >= 0.45) return 'relevance-high';
    if (score >= 0.38) return 'relevance-medium';
    return 'relevance-low';
  }

  /**
   * Get human-readable label for relevance score
   */
  getRelevanceLabel(score: number): string {
    if (score >= 0.45) return 'Strong';
    if (score >= 0.38) return 'Good';
    return 'Related';
  }
}
