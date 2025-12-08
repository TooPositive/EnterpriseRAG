import { Component, input, computed } from '@angular/core';
import { CommonModule } from '@angular/common';
import { CardData } from '../../../core/models';

/**
 * Generative UI Card Component - Enterprise Edition
 *
 * Renders a responsive grid of KPI/metric cards with
 * auto-detected icons and color schemes.
 */
@Component({
  selector: 'app-gen-card',
  standalone: true,
  imports: [CommonModule],
  template: `
    <div class="kpi-grid">
      @for (card of processedCards(); track card.title; let i = $index) {
        <div class="kpi-card" [class]="'accent-' + card.colorScheme">
          <!-- Accent bar -->
          <div class="kpi-accent"></div>

          <div class="kpi-content">
            <!-- Icon -->
            <div class="kpi-icon">
              <ng-container [ngSwitch]="card.detectedIcon">
                <svg *ngSwitchCase="'money'" viewBox="0 0 24 24" fill="none" stroke="currentColor">
                  <path stroke-linecap="round" stroke-linejoin="round" stroke-width="1.5" d="M12 8c-1.657 0-3 .895-3 2s1.343 2 3 2 3 .895 3 2-1.343 2-3 2m0-8c1.11 0 2.08.402 2.599 1M12 8V7m0 1v8m0 0v1m0-1c-1.11 0-2.08-.402-2.599-1M21 12a9 9 0 11-18 0 9 9 0 0118 0z"/>
                </svg>
                <svg *ngSwitchCase="'users'" viewBox="0 0 24 24" fill="none" stroke="currentColor">
                  <path stroke-linecap="round" stroke-linejoin="round" stroke-width="1.5" d="M17 20h5v-2a3 3 0 00-5.356-1.857M17 20H7m10 0v-2c0-.656-.126-1.283-.356-1.857M7 20H2v-2a3 3 0 015.356-1.857M7 20v-2c0-.656.126-1.283.356-1.857m0 0a5.002 5.002 0 019.288 0M15 7a3 3 0 11-6 0 3 3 0 016 0zm6 3a2 2 0 11-4 0 2 2 0 014 0zM7 10a2 2 0 11-4 0 2 2 0 014 0z"/>
                </svg>
                <svg *ngSwitchCase="'percent'" viewBox="0 0 24 24" fill="none" stroke="currentColor">
                  <path stroke-linecap="round" stroke-linejoin="round" stroke-width="1.5" d="M9 14l6-6m-5.5.5h.01m4.99 5h.01M19 21V5a2 2 0 00-2-2H7a2 2 0 00-2 2v16l3.5-2 3.5 2 3.5-2 3.5 2zM10 8.5a.5.5 0 11-1 0 .5.5 0 011 0zm5 5a.5.5 0 11-1 0 .5.5 0 011 0z"/>
                </svg>
                <svg *ngSwitchCase="'time'" viewBox="0 0 24 24" fill="none" stroke="currentColor">
                  <path stroke-linecap="round" stroke-linejoin="round" stroke-width="1.5" d="M12 8v4l3 3m6-3a9 9 0 11-18 0 9 9 0 0118 0z"/>
                </svg>
                <svg *ngSwitchCase="'chart'" viewBox="0 0 24 24" fill="none" stroke="currentColor">
                  <path stroke-linecap="round" stroke-linejoin="round" stroke-width="1.5" d="M9 19v-6a2 2 0 00-2-2H5a2 2 0 00-2 2v6a2 2 0 002 2h2a2 2 0 002-2zm0 0V9a2 2 0 012-2h2a2 2 0 012 2v10m-6 0a2 2 0 002 2h2a2 2 0 002-2m0 0V5a2 2 0 012-2h2a2 2 0 012 2v14a2 2 0 01-2 2h-2a2 2 0 01-2-2z"/>
                </svg>
                <svg *ngSwitchCase="'target'" viewBox="0 0 24 24" fill="none" stroke="currentColor">
                  <path stroke-linecap="round" stroke-linejoin="round" stroke-width="1.5" d="M9 12l2 2 4-4m5.618-4.016A11.955 11.955 0 0112 2.944a11.955 11.955 0 01-8.618 3.04A12.02 12.02 0 003 9c0 5.591 3.824 10.29 9 11.622 5.176-1.332 9-6.03 9-11.622 0-1.042-.133-2.052-.382-3.016z"/>
                </svg>
                <svg *ngSwitchDefault viewBox="0 0 24 24" fill="none" stroke="currentColor">
                  <path stroke-linecap="round" stroke-linejoin="round" stroke-width="1.5" d="M9 19v-6a2 2 0 00-2-2H5a2 2 0 00-2 2v6a2 2 0 002 2h2a2 2 0 002-2zm0 0V9a2 2 0 012-2h2a2 2 0 012 2v10m-6 0a2 2 0 002 2h2a2 2 0 002-2m0 0V5a2 2 0 012-2h2a2 2 0 012 2v14a2 2 0 01-2 2h-2a2 2 0 01-2-2z"/>
                </svg>
              </ng-container>
            </div>

            <!-- Metric info -->
            <div class="kpi-info">
              <span class="kpi-label">{{ card.title }}</span>
              <span class="kpi-value">{{ card.value }}</span>
            </div>
          </div>
        </div>
      } @empty {
        <div class="empty-state">No metrics to display</div>
      }
    </div>
  `,
  styles: [`
    :host {
      display: block;
    }

    .kpi-grid {
      @apply grid grid-cols-2 lg:grid-cols-3 gap-3 p-2;
    }

    .kpi-card {
      @apply relative bg-white dark:bg-secondary-800/60 rounded-xl overflow-hidden;
      @apply border border-secondary-200/80 dark:border-secondary-700/50;
      @apply transition-all duration-200;
      @apply hover:shadow-md hover:border-secondary-300 dark:hover:border-secondary-600;
    }

    .kpi-accent {
      @apply absolute top-0 left-0 right-0 h-1;
    }

    .accent-blue .kpi-accent { @apply bg-blue-500; }
    .accent-emerald .kpi-accent { @apply bg-emerald-500; }
    .accent-violet .kpi-accent { @apply bg-violet-500; }
    .accent-amber .kpi-accent { @apply bg-amber-500; }
    .accent-rose .kpi-accent { @apply bg-rose-500; }
    .accent-cyan .kpi-accent { @apply bg-cyan-500; }

    .accent-blue .kpi-icon { @apply text-blue-500 bg-blue-50 dark:bg-blue-900/20; }
    .accent-emerald .kpi-icon { @apply text-emerald-500 bg-emerald-50 dark:bg-emerald-900/20; }
    .accent-violet .kpi-icon { @apply text-violet-500 bg-violet-50 dark:bg-violet-900/20; }
    .accent-amber .kpi-icon { @apply text-amber-500 bg-amber-50 dark:bg-amber-900/20; }
    .accent-rose .kpi-icon { @apply text-rose-500 bg-rose-50 dark:bg-rose-900/20; }
    .accent-cyan .kpi-icon { @apply text-cyan-500 bg-cyan-50 dark:bg-cyan-900/20; }

    .kpi-content {
      @apply flex items-center gap-3 p-4 pt-5;
    }

    .kpi-icon {
      @apply w-10 h-10 rounded-lg flex items-center justify-center flex-shrink-0;
    }

    .kpi-icon svg {
      @apply w-5 h-5;
    }

    .kpi-info {
      @apply flex flex-col min-w-0;
    }

    .kpi-label {
      @apply text-xs font-medium text-secondary-500 dark:text-secondary-400 truncate;
    }

    .kpi-value {
      @apply text-xl font-bold text-secondary-900 dark:text-white truncate;
      @apply mt-0.5;
    }

    .empty-state {
      @apply col-span-full text-center py-8 text-secondary-400;
    }
  `]
})
export class GenCardComponent {
  data = input.required<CardData[]>();

  private colorSchemes = ['blue', 'emerald', 'violet', 'amber', 'rose', 'cyan'];

  processedCards = computed(() => {
    return this.data().map((card, index) => ({
      ...card,
      detectedIcon: this.detectIcon(card.title, card.value),
      colorScheme: this.colorSchemes[index % this.colorSchemes.length]
    }));
  });

  private detectIcon(title: string, value: string): string {
    const t = (title + ' ' + value).toLowerCase();
    if (t.includes('$') || t.includes('revenue') || t.includes('cost') || t.includes('pipeline')) return 'money';
    if (t.includes('customer') || t.includes('user') || t.includes('logo')) return 'users';
    if (t.includes('%') || t.includes('rate') || t.includes('ratio')) return 'percent';
    if (t.includes('day') || t.includes('time') || t.includes('cycle')) return 'time';
    if (t.includes('win') || t.includes('close') || t.includes('conversion')) return 'target';
    return 'chart';
  }
}
