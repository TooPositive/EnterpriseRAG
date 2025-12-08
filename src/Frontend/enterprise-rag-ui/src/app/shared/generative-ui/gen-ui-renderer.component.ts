import { Component, input, output, computed } from '@angular/core';
import { CommonModule } from '@angular/common';
import {
  GenerativeUIPayload,
  UIAction,
  ChartData,
  TableData,
  CardData,
  FormData,
} from '../../core/models';
import { GenChartComponent } from './gen-chart/gen-chart.component';
import { GenTableComponent } from './gen-table/gen-table.component';
import { GenCardComponent } from './gen-card/gen-card.component';
import { GenFormComponent } from './gen-form/gen-form.component';
import { UiActionsComponent } from './ui-actions/ui-actions.component';

/**
 * Generative UI Renderer Component
 *
 * Dynamically renders UI components based on the payload type from the backend.
 * This is the main entry point for all Generative UI rendering.
 *
 * Supported types:
 * - chart: Renders charts using Chart.js
 * - table: Renders sortable data tables
 * - cards: Renders card grid layouts
 * - form: Renders dynamic forms (placeholder)
 * - text: Renders formatted text
 */
@Component({
  selector: 'app-gen-ui-renderer',
  standalone: true,
  imports: [
    CommonModule,
    GenChartComponent,
    GenTableComponent,
    GenCardComponent,
    GenFormComponent,
    UiActionsComponent,
  ],
  template: `
    @if (payload(); as p) {
      <div class="gen-ui-renderer mt-4">
        <!-- Main content based on type -->
        <div class="gen-ui-content bg-secondary-50 dark:bg-secondary-900 rounded-lg border border-secondary-200 dark:border-secondary-700 overflow-hidden">
          @switch (p.type) {
            @case ('chart') {
              <app-gen-chart [data]="chartData()" />
            }
            @case ('table') {
              <app-gen-table [data]="tableData()" [actions]="p.actions" />
            }
            @case ('cards') {
              <app-gen-card [data]="cardsData()" />
            }
            @case ('form') {
              <app-gen-form
                [data]="asFormData(p.data)"
                (formSubmit)="onFormSubmit($event)"
                (actionClick)="onActionClick($event)"
              />
            }
            @case ('text') {
              <div class="p-4 prose dark:prose-invert max-w-none">
                <div [innerHTML]="asTextData(p.data)"></div>
              </div>
            }
            @default {
              <!-- Fallback for unknown types -->
              <div class="p-4">
                <pre class="text-xs text-secondary-600 dark:text-secondary-400 bg-secondary-100 dark:bg-secondary-800 p-3 rounded overflow-auto">{{ p.data | json }}</pre>
              </div>
            }
          }
        </div>

        <!-- Actions (shown below the main content) -->
        @if (p.actions && p.actions.length > 0) {
          <div class="mt-3">
            <app-ui-actions
              [actions]="p.actions"
              (actionClick)="onActionClick($event)"
            />
          </div>
        }
      </div>
    }
  `,
  styles: [`
    :host {
      display: block;
    }

    .gen-ui-renderer {
      @apply animate-fade-in;
    }
  `]
})
export class GenUiRendererComponent {
  payload = input<GenerativeUIPayload | null>(null);
  actionClick = output<UIAction>();
  formSubmit = output<Record<string, unknown>>();

  /**
   * Computed signal for chart data - transforms once per payload change
   */
  chartData = computed<ChartData>(() => {
    const p = this.payload();
    if (!p || p.type !== 'chart') {
      return { chartType: 'bar', labels: [], datasets: [], title: '' };
    }
    const raw = p.data as {
      type?: string;
      title?: string;
      data?: { labels?: string[]; datasets?: unknown[] };
    };
    return {
      chartType: (raw.type || 'bar') as ChartData['chartType'],
      labels: raw.data?.labels || [],
      datasets: (raw.data?.datasets || []) as ChartData['datasets'],
      title: raw.title,
    };
  });

  /**
   * Computed signal for table data
   */
  tableData = computed<TableData>(() => {
    const p = this.payload();
    if (!p || p.type !== 'table') {
      return { columns: [], rows: [] };
    }
    return p.data as TableData;
  });

  /**
   * Computed signal for cards data
   */
  cardsData = computed<CardData[]>(() => {
    const p = this.payload();
    if (!p || p.type !== 'cards') {
      return [];
    }
    const raw = p.data as { cards?: CardData[] } | CardData[];
    if (Array.isArray(raw)) {
      return raw;
    }
    return raw.cards || [];
  });

  /**
   * Type guard/cast for form data
   */
  asFormData(data: unknown): FormData {
    return data as FormData;
  }

  /**
   * Type guard/cast for text data with HTML sanitization
   */
  asTextData(data: unknown): string {
    const raw = String(data);
    // Sanitize HTML to prevent XSS
    return raw
      .replace(/&/g, '&amp;')
      .replace(/</g, '&lt;')
      .replace(/>/g, '&gt;')
      .replace(/"/g, '&quot;')
      .replace(/'/g, '&#039;')
      // Allow basic markdown-style formatting after escaping
      .replace(/\*\*([^*]+)\*\*/g, '<strong>$1</strong>')
      .replace(/\*([^*]+)\*/g, '<em>$1</em>')
      .replace(/\n/g, '<br>');
  }

  /**
   * Handle form submission
   */
  onFormSubmit(formValues: Record<string, unknown>): void {
    this.formSubmit.emit(formValues);
  }

  /**
   * Handle action button clicks
   */
  onActionClick(action: UIAction): void {
    // Emit to parent for handling
    this.actionClick.emit(action);

    // Also handle some actions directly
    switch (action.actionType) {
      case 'link':
        window.open(action.value, '_blank', 'noopener,noreferrer');
        break;
      case 'prompt':
        // Let parent handle this
        break;
      case 'function':
        // Let parent handle this
        break;
    }
  }
}
