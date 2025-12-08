import { Component, input, computed } from '@angular/core';
import { CommonModule, DecimalPipe, PercentPipe } from '@angular/common';
import { CacheMetrics } from '../dashboard.models';

/**
 * Cost Tracker Component
 *
 * Displays detailed cost and token usage information:
 * - Token usage breakdown
 * - Cost per query average
 * - Savings analysis
 * - Usage trends
 */
@Component({
  selector: 'app-cost-tracker',
  standalone: true,
  imports: [CommonModule, DecimalPipe, PercentPipe],
  template: `
    <div class="bg-white dark:bg-secondary-800 rounded-xl shadow-sm border border-secondary-200 dark:border-secondary-700 p-6">
      <div class="flex items-center justify-between mb-6">
        <h3 class="text-lg font-semibold text-secondary-900 dark:text-white">
          Cost Analysis
        </h3>
        <span class="px-3 py-1 text-xs font-medium bg-primary-100 dark:bg-primary-900/30 text-primary-700 dark:text-primary-300 rounded-full">
          Live Data
        </span>
      </div>

      <!-- Cost Breakdown -->
      <div class="space-y-4">
        <!-- Estimated Total Cost -->
        <div class="flex items-center justify-between p-4 bg-secondary-50 dark:bg-secondary-700/50 rounded-lg">
          <div class="flex items-center gap-3">
            <div class="p-2 bg-amber-100 dark:bg-amber-900/30 rounded-lg">
              <svg class="w-5 h-5 text-amber-600 dark:text-amber-400" fill="none" stroke="currentColor" viewBox="0 0 24 24">
                <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2"
                      d="M17 9V7a2 2 0 00-2-2H5a2 2 0 00-2 2v6a2 2 0 002 2h2m2 4h10a2 2 0 002-2v-6a2 2 0 00-2-2H9a2 2 0 00-2 2v6a2 2 0 002 2zm7-5a2 2 0 11-4 0 2 2 0 014 0z" />
              </svg>
            </div>
            <div>
              <p class="text-sm text-secondary-500 dark:text-secondary-400">Estimated Total Cost</p>
              <p class="font-semibold text-secondary-900 dark:text-white">
                {{ '$' + (estimatedTotalCost() | number:'1.2-2') }}
              </p>
            </div>
          </div>
          <div class="text-right">
            <p class="text-xs text-secondary-500 dark:text-secondary-400">Without cache</p>
            <p class="text-sm font-medium text-secondary-600 dark:text-secondary-300">
              {{ '$' + (estimatedCostWithoutCache() | number:'1.2-2') }}
            </p>
          </div>
        </div>

        <!-- Savings Highlight -->
        <div class="flex items-center justify-between p-4 bg-emerald-50 dark:bg-emerald-900/20 rounded-lg border border-emerald-200 dark:border-emerald-800">
          <div class="flex items-center gap-3">
            <div class="p-2 bg-emerald-100 dark:bg-emerald-900/30 rounded-lg">
              <svg class="w-5 h-5 text-emerald-600 dark:text-emerald-400" fill="none" stroke="currentColor" viewBox="0 0 24 24">
                <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2"
                      d="M9 12l2 2 4-4m5.618-4.016A11.955 11.955 0 0112 2.944a11.955 11.955 0 01-8.618 3.04A12.02 12.02 0 003 9c0 5.591 3.824 10.29 9 11.622 5.176-1.332 9-6.03 9-11.622 0-1.042-.133-2.052-.382-3.016z" />
              </svg>
            </div>
            <div>
              <p class="text-sm text-emerald-700 dark:text-emerald-300">Total Savings</p>
              <p class="font-semibold text-emerald-800 dark:text-emerald-200">
                {{ '$' + (metrics()?.estimatedCostSavings | number:'1.2-2') }}
              </p>
            </div>
          </div>
          <div class="text-right">
            <p class="text-xs text-emerald-600 dark:text-emerald-400">Savings Rate</p>
            <p class="text-sm font-medium text-emerald-700 dark:text-emerald-300">
              {{ savingsRate() | percent:'1.0-0' }}
            </p>
          </div>
        </div>

        <!-- Query Statistics -->
        <div class="grid grid-cols-2 gap-4 mt-4">
          <div class="p-4 bg-secondary-50 dark:bg-secondary-700/50 rounded-lg">
            <div class="flex items-center gap-2 mb-1">
              <svg class="w-4 h-4 text-secondary-500" fill="none" stroke="currentColor" viewBox="0 0 24 24">
                <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2"
                      d="M13 10V3L4 14h7v7l9-11h-7z" />
              </svg>
              <p class="text-xs text-secondary-500 dark:text-secondary-400">Avg. Cost/Query</p>
            </div>
            <p class="text-lg font-semibold text-secondary-900 dark:text-white">
              {{ '$' + (avgCostPerQuery() | number:'1.4-4') }}
            </p>
          </div>
          <div class="p-4 bg-secondary-50 dark:bg-secondary-700/50 rounded-lg">
            <div class="flex items-center gap-2 mb-1">
              <svg class="w-4 h-4 text-secondary-500" fill="none" stroke="currentColor" viewBox="0 0 24 24">
                <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2"
                      d="M4 7v10c0 2.21 3.582 4 8 4s8-1.79 8-4V7M4 7c0 2.21 3.582 4 8 4s8-1.79 8-4M4 7c0-2.21 3.582-4 8-4s8 1.79 8 4" />
              </svg>
              <p class="text-xs text-secondary-500 dark:text-secondary-400">Cache Misses</p>
            </div>
            <p class="text-lg font-semibold text-secondary-900 dark:text-white">
              {{ metrics()?.cacheMisses | number:'1.0-0' }}
            </p>
          </div>
        </div>

        <!-- Cost Projection -->
        @if (hasProjection()) {
          <div class="mt-4 p-4 bg-primary-50 dark:bg-primary-900/20 rounded-lg border border-primary-200 dark:border-primary-800">
            <p class="text-sm font-medium text-primary-800 dark:text-primary-200 mb-1">
              Monthly Projection
            </p>
            <p class="text-xs text-primary-600 dark:text-primary-400">
              Based on current usage, estimated monthly cost:
              <span class="font-semibold">{{ '$' + (monthlyProjection() | number:'1.2-2') }}</span>
            </p>
          </div>
        }
      </div>
    </div>
  `,
  styles: [`
    :host {
      display: block;
    }
  `]
})
export class CostTrackerComponent {
  metrics = input<CacheMetrics | null>(null);

  /** Average cost per query (assuming $0.002 per non-cached query) */
  private readonly COST_PER_QUERY = 0.002;

  estimatedTotalCost = computed(() => {
    const m = this.metrics();
    if (!m) return 0;
    return m.cacheMisses * this.COST_PER_QUERY;
  });

  estimatedCostWithoutCache = computed(() => {
    const m = this.metrics();
    if (!m) return 0;
    return m.totalQueries * this.COST_PER_QUERY;
  });

  savingsRate = computed(() => {
    const total = this.estimatedCostWithoutCache();
    if (total === 0) return 0;
    return (this.metrics()?.estimatedCostSavings ?? 0) / total;
  });

  avgCostPerQuery = computed(() => {
    const m = this.metrics();
    if (!m || m.totalQueries === 0) return 0;
    return this.estimatedTotalCost() / m.totalQueries;
  });

  hasProjection = computed(() => {
    return (this.metrics()?.totalQueries ?? 0) > 0;
  });

  /** Project monthly cost based on daily average (assuming 30-day month) */
  monthlyProjection = computed(() => {
    const m = this.metrics();
    if (!m) return 0;
    // Estimate based on current total (assume data spans ~1 day for demo)
    return this.estimatedTotalCost() * 30;
  });
}
