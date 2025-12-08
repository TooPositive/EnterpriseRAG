import { Component, input, output } from '@angular/core';
import { CommonModule } from '@angular/common';
import { UIAction } from '../../../core/models';

/**
 * UI Actions Component
 *
 * Renders action buttons from Generative UI payloads.
 * Supports prompt, link, and function action types with distinct styling.
 */
@Component({
  selector: 'app-ui-actions',
  standalone: true,
  imports: [CommonModule],
  template: `
    <div class="ui-actions-container flex flex-wrap gap-2">
      @for (action of actions(); track action.label) {
        <button
          (click)="handleAction(action)"
          class="action-btn inline-flex items-center gap-2 px-3 py-1.5 text-sm font-medium rounded-lg transition-all duration-200"
          [ngClass]="getActionClasses(action.actionType)"
        >
          <!-- Icon based on action type -->
          @switch (action.actionType) {
            @case ('prompt') {
              <svg class="w-4 h-4" fill="none" stroke="currentColor" viewBox="0 0 24 24">
                <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2"
                      d="M8 12h.01M12 12h.01M16 12h.01M21 12c0 4.418-4.03 8-9 8a9.863 9.863 0 01-4.255-.949L3 20l1.395-3.72C3.512 15.042 3 13.574 3 12c0-4.418 4.03-8 9-8s9 3.582 9 8z" />
              </svg>
            }
            @case ('link') {
              <svg class="w-4 h-4" fill="none" stroke="currentColor" viewBox="0 0 24 24">
                <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2"
                      d="M10 6H6a2 2 0 00-2 2v10a2 2 0 002 2h10a2 2 0 002-2v-4M14 4h6m0 0v6m0-6L10 14" />
              </svg>
            }
            @case ('function') {
              <svg class="w-4 h-4" fill="none" stroke="currentColor" viewBox="0 0 24 24">
                <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2"
                      d="M13 10V3L4 14h7v7l9-11h-7z" />
              </svg>
            }
          }
          <span>{{ action.label }}</span>
        </button>
      }
    </div>
  `,
  styles: [`
    :host {
      display: block;
    }

    .action-btn {
      &:focus {
        @apply outline-none ring-2 ring-offset-2 ring-primary-500;
      }
    }
  `]
})
export class UiActionsComponent {
  actions = input.required<UIAction[]>();
  actionClick = output<UIAction>();

  handleAction(action: UIAction): void {
    this.actionClick.emit(action);
  }

  getActionClasses(actionType: string): string {
    switch (actionType) {
      case 'prompt':
        return 'bg-primary-100 text-primary-700 hover:bg-primary-200 dark:bg-primary-900 dark:text-primary-300 dark:hover:bg-primary-800 border border-primary-200 dark:border-primary-700';
      case 'link':
        return 'bg-accent-100 text-accent-700 hover:bg-accent-200 dark:bg-accent-900 dark:text-accent-300 dark:hover:bg-accent-800 border border-accent-200 dark:border-accent-700';
      case 'function':
        return 'bg-secondary-100 text-secondary-700 hover:bg-secondary-200 dark:bg-secondary-700 dark:text-secondary-300 dark:hover:bg-secondary-600 border border-secondary-200 dark:border-secondary-600';
      default:
        return 'bg-secondary-100 text-secondary-700 hover:bg-secondary-200 dark:bg-secondary-700 dark:text-secondary-300 dark:hover:bg-secondary-600';
    }
  }
}
