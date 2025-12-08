import { Component, input, computed } from '@angular/core';
import { CommonModule, DecimalPipe, PercentPipe } from '@angular/common';
import { CacheMetrics } from '../dashboard.models';

/**
 * Metrics Overview Component
 *
 * Displays high-level metrics cards showing:
 * - Total queries processed
 * - Cache hit rate
 * - Estimated cost savings
 * - Cache efficiency status
 */
@Component({
  selector: 'app-metrics-overview',
  standalone: true,
  imports: [CommonModule, DecimalPipe, PercentPipe],
  template: `
    <div class="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-4 gap-4">
      <!-- Total Queries Card -->
      <div class="p-5 bg-white dark:bg-secondary-800 rounded-xl shadow-sm border border-secondary-200 dark:border-secondary-700 transition-shadow duration-200 hover:shadow-md">
        <div class="flex items-center justify-between">
          <div>
            <p class="text-sm font-medium text-secondary-500 dark:text-secondary-400">
              Total Queries
            </p>
            <p class="mt-1 text-2xl font-semibold text-secondary-900 dark:text-white">
              {{ metrics()?.totalQueries | number:'1.0-0' }}
            </p>
          </div>
          <div class="p-3 bg-primary-100 dark:bg-primary-900/30 rounded-xl">
            <svg class="w-6 h-6 text-primary-600 dark:text-primary-400" fill="none" stroke="currentColor" viewBox="0 0 24 24">
              <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2"
                    d="M8 12h.01M12 12h.01M16 12h.01M21 12c0 4.418-4.03 8-9 8a9.863 9.863 0 01-4.255-.949L3 20l1.395-3.72C3.512 15.042 3 13.574 3 12c0-4.418 4.03-8 9-8s9 3.582 9 8z" />
            </svg>
          </div>
        </div>
        <p class="mt-2 text-xs text-secondary-500 dark:text-secondary-400">
          All-time processed queries
        </p>
      </div>

      <!-- Cache Hits Card -->
      <div class="p-5 bg-white dark:bg-secondary-800 rounded-xl shadow-sm border border-secondary-200 dark:border-secondary-700 transition-shadow duration-200 hover:shadow-md">
        <div class="flex items-center justify-between">
          <div>
            <p class="text-sm font-medium text-secondary-500 dark:text-secondary-400">
              Cache Hits
            </p>
            <p class="mt-1 text-2xl font-semibold text-secondary-900 dark:text-white">
              {{ metrics()?.cacheHits | number:'1.0-0' }}
            </p>
          </div>
          <div class="p-3 bg-emerald-100 dark:bg-emerald-900/30 rounded-xl">
            <svg class="w-6 h-6 text-emerald-600 dark:text-emerald-400" fill="none" stroke="currentColor" viewBox="0 0 24 24">
              <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2"
                    d="M9 12l2 2 4-4m6 2a9 9 0 11-18 0 9 9 0 0118 0z" />
            </svg>
          </div>
        </div>
        <p class="mt-2 text-xs text-secondary-500 dark:text-secondary-400">
          Responses served from cache
        </p>
      </div>

      <!-- Hit Rate Card -->
      <div class="p-5 bg-white dark:bg-secondary-800 rounded-xl shadow-sm border border-secondary-200 dark:border-secondary-700 transition-shadow duration-200 hover:shadow-md">
        <div class="flex items-center justify-between">
          <div>
            <p class="text-sm font-medium text-secondary-500 dark:text-secondary-400">
              Hit Rate
            </p>
            <p class="mt-1 text-2xl font-semibold" [class]="hitRateColorClass()">
              {{ metrics()?.hitRate | percent:'1.1-1' }}
            </p>
          </div>
          <div class="p-3 rounded-xl" [class]="hitRateBgClass()">
            <svg class="w-6 h-6" [class]="hitRateIconClass()" fill="none" stroke="currentColor" viewBox="0 0 24 24">
              <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2"
                    d="M13 7h8m0 0v8m0-8l-8 8-4-4-6 6" />
            </svg>
          </div>
        </div>
        <p class="mt-2 text-xs text-secondary-500 dark:text-secondary-400">
          {{ hitRateDescription() }}
        </p>
      </div>

      <!-- Cost Savings Card -->
      <div class="p-5 bg-white dark:bg-secondary-800 rounded-xl shadow-sm border border-secondary-200 dark:border-secondary-700 transition-shadow duration-200 hover:shadow-md">
        <div class="flex items-center justify-between">
          <div>
            <p class="text-sm font-medium text-secondary-500 dark:text-secondary-400">
              Est. Cost Savings
            </p>
            <p class="mt-1 text-2xl font-semibold text-emerald-600 dark:text-emerald-400">
              {{ '$' + (metrics()?.estimatedCostSavings | number:'1.2-2') }}
            </p>
          </div>
          <div class="p-3 bg-emerald-100 dark:bg-emerald-900/30 rounded-xl">
            <svg class="w-6 h-6 text-emerald-600 dark:text-emerald-400" fill="none" stroke="currentColor" viewBox="0 0 24 24">
              <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2"
                    d="M12 8c-1.657 0-3 .895-3 2s1.343 2 3 2 3 .895 3 2-1.343 2-3 2m0-8c1.11 0 2.08.402 2.599 1M12 8V7m0 1v8m0 0v1m0-1c-1.11 0-2.08-.402-2.599-1M21 12a9 9 0 11-18 0 9 9 0 0118 0z" />
            </svg>
          </div>
        </div>
        <p class="mt-2 text-xs text-secondary-500 dark:text-secondary-400">
          Saved through semantic caching
        </p>
      </div>
    </div>
  `,
  styles: [`
    :host {
      display: block;
    }
  `]
})
export class MetricsOverviewComponent {
  metrics = input<CacheMetrics | null>(null);

  hitRateColorClass = computed(() => {
    const rate = this.metrics()?.hitRate ?? 0;
    if (rate >= 0.7) return 'text-emerald-600 dark:text-emerald-400';
    if (rate >= 0.4) return 'text-amber-600 dark:text-amber-400';
    return 'text-red-600 dark:text-red-400';
  });

  hitRateBgClass = computed(() => {
    const rate = this.metrics()?.hitRate ?? 0;
    if (rate >= 0.7) return 'bg-emerald-100 dark:bg-emerald-900/30';
    if (rate >= 0.4) return 'bg-amber-100 dark:bg-amber-900/30';
    return 'bg-red-100 dark:bg-red-900/30';
  });

  hitRateIconClass = computed(() => {
    const rate = this.metrics()?.hitRate ?? 0;
    if (rate >= 0.7) return 'text-emerald-600 dark:text-emerald-400';
    if (rate >= 0.4) return 'text-amber-600 dark:text-amber-400';
    return 'text-red-600 dark:text-red-400';
  });

  hitRateDescription = computed(() => {
    const rate = this.metrics()?.hitRate ?? 0;
    if (rate >= 0.7) return 'Excellent cache performance';
    if (rate >= 0.4) return 'Good cache utilization';
    return 'Consider query optimization';
  });
}
