import { Component, input, output, signal, computed } from '@angular/core';
import { CommonModule } from '@angular/common';
import { TableData, UIAction } from '../../../core/models';

type SortDirection = 'asc' | 'desc' | null;

interface SortState {
  column: string | null;
  direction: SortDirection;
}

/**
 * Generative UI Table Component
 *
 * Renders sortable, responsive data tables based on backend data.
 * Supports column sorting, alternating row colors, and horizontal scroll on mobile.
 */
@Component({
  selector: 'app-gen-table',
  standalone: true,
  imports: [CommonModule],
  template: `
    <div class="gen-table-container">
      @if (data().title) {
        <h3 class="text-lg font-semibold text-secondary-800 dark:text-secondary-200 mb-4">
          {{ data().title }}
        </h3>
      }

      <div class="overflow-x-auto rounded-lg border border-secondary-200 dark:border-secondary-700">
        <table class="min-w-full divide-y divide-secondary-200 dark:divide-secondary-700">
          <!-- Header -->
          <thead class="bg-secondary-50 dark:bg-secondary-800">
            <tr>
              @for (column of data().columns; track column.field) {
                <th
                  scope="col"
                  class="px-4 py-3 text-left text-xs font-semibold text-secondary-600 dark:text-secondary-300 uppercase tracking-wider"
                  [class.cursor-pointer]="column.sortable !== false"
                  [class.select-none]="column.sortable !== false"
                  [class.hover:bg-secondary-100]="column.sortable !== false"
                  [class.dark:hover:bg-secondary-700]="column.sortable !== false"
                  (click)="column.sortable !== false && toggleSort(column.field)"
                >
                  <div class="flex items-center gap-2">
                    <span>{{ column.header }}</span>
                    @if (column.sortable !== false) {
                      <span class="inline-flex flex-col">
                        <svg
                          class="w-3 h-3 -mb-1"
                          [class.text-primary-500]="sortState().column === column.field && sortState().direction === 'asc'"
                          [class.text-secondary-400]="sortState().column !== column.field || sortState().direction !== 'asc'"
                          viewBox="0 0 24 24" fill="currentColor"
                        >
                          <path d="M12 8l-6 6h12z"/>
                        </svg>
                        <svg
                          class="w-3 h-3 -mt-1"
                          [class.text-primary-500]="sortState().column === column.field && sortState().direction === 'desc'"
                          [class.text-secondary-400]="sortState().column !== column.field || sortState().direction !== 'desc'"
                          viewBox="0 0 24 24" fill="currentColor"
                        >
                          <path d="M12 16l-6-6h12z"/>
                        </svg>
                      </span>
                    }
                  </div>
                </th>
              }
            </tr>
          </thead>

          <!-- Body -->
          <tbody class="bg-white dark:bg-secondary-900 divide-y divide-secondary-200 dark:divide-secondary-700">
            @for (row of sortedRows(); track $index; let odd = $odd) {
              <tr
                class="transition-colors hover:bg-primary-50 dark:hover:bg-primary-900"
                [ngClass]="{ 'bg-secondary-50 dark:bg-secondary-800': odd }"
              >
                @for (column of data().columns; track column.field) {
                  <td class="px-4 py-3 text-sm text-secondary-700 dark:text-secondary-300 whitespace-nowrap">
                    {{ formatCellValue(row[column.field]) }}
                  </td>
                }
              </tr>
            } @empty {
              <tr>
                <td
                  [attr.colspan]="data().columns.length"
                  class="px-4 py-8 text-center text-secondary-500 dark:text-secondary-400"
                >
                  No data available
                </td>
              </tr>
            }
          </tbody>
        </table>
      </div>

      <!-- Row count -->
      @if (data().rows.length > 0) {
        <div class="mt-2 text-xs text-secondary-500 dark:text-secondary-400">
          Showing {{ data().rows.length }} rows
        </div>
      }
    </div>
  `,
  styles: [`
    :host {
      display: block;
    }

    .gen-table-container {
      @apply p-4 bg-white dark:bg-secondary-800 rounded-lg;
    }
  `]
})
export class GenTableComponent {
  data = input.required<TableData>();
  actions = input<UIAction[]>();

  actionClick = output<UIAction>();

  private readonly _sortState = signal<SortState>({ column: null, direction: null });
  readonly sortState = this._sortState.asReadonly();

  readonly sortedRows = computed(() => {
    const rows = this.data().rows;
    const { column, direction } = this._sortState();

    if (!column || !direction) {
      return rows;
    }

    return [...rows].sort((a, b) => {
      const aVal = a[column];
      const bVal = b[column];

      // Handle null/undefined
      if (aVal == null && bVal == null) return 0;
      if (aVal == null) return direction === 'asc' ? -1 : 1;
      if (bVal == null) return direction === 'asc' ? 1 : -1;

      // Numeric comparison
      if (typeof aVal === 'number' && typeof bVal === 'number') {
        return direction === 'asc' ? aVal - bVal : bVal - aVal;
      }

      // String comparison
      const aStr = String(aVal).toLowerCase();
      const bStr = String(bVal).toLowerCase();
      const comparison = aStr.localeCompare(bStr);
      return direction === 'asc' ? comparison : -comparison;
    });
  });

  toggleSort(columnKey: string): void {
    const currentState = this._sortState();

    if (currentState.column !== columnKey) {
      // New column, start with ascending
      this._sortState.set({ column: columnKey, direction: 'asc' });
    } else if (currentState.direction === 'asc') {
      // Same column, switch to descending
      this._sortState.set({ column: columnKey, direction: 'desc' });
    } else {
      // Same column descending, clear sort
      this._sortState.set({ column: null, direction: null });
    }
  }

  formatCellValue(value: unknown): string {
    if (value == null) {
      return '-';
    }
    if (typeof value === 'boolean') {
      return value ? 'Yes' : 'No';
    }
    if (typeof value === 'number') {
      // Format numbers with locale
      return value.toLocaleString();
    }
    return String(value);
  }
}
