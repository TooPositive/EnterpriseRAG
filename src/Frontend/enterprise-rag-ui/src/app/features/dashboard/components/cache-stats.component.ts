import {
  Component,
  input,
  computed,
  ElementRef,
  ViewChild,
  AfterViewInit,
  OnChanges,
  SimpleChanges,
  OnDestroy,
} from '@angular/core';
import { CommonModule, PercentPipe } from '@angular/common';
import { Chart, ChartConfiguration, ChartOptions, registerables } from 'chart.js';
import { CacheMetrics } from '../dashboard.models';

// Register all Chart.js components
Chart.register(...registerables);

/**
 * Cache Stats Component
 *
 * Visualizes cache hit/miss ratio using a Chart.js doughnut chart.
 * Provides real-time feedback on cache performance.
 */
@Component({
  selector: 'app-cache-stats',
  standalone: true,
  imports: [CommonModule, PercentPipe],
  template: `
    <div class="bg-white dark:bg-secondary-800 rounded-xl shadow-sm border border-secondary-200 dark:border-secondary-700 p-6">
      <div class="flex items-center justify-between mb-6">
        <h3 class="text-lg font-semibold text-secondary-900 dark:text-white">
          Cache Performance
        </h3>
        <div class="flex items-center gap-2">
          <span class="w-2 h-2 rounded-full animate-pulse" [class]="statusIndicatorClass()"></span>
          <span class="text-xs text-secondary-500 dark:text-secondary-400">
            {{ statusText() }}
          </span>
        </div>
      </div>

      <div class="flex flex-col lg:flex-row items-center gap-6">
        <!-- Chart -->
        <div class="relative w-48 h-48 flex-shrink-0">
          <canvas #chartCanvas></canvas>
          <!-- Center label -->
          <div class="absolute inset-0 flex flex-col items-center justify-center pointer-events-none">
            <span class="text-3xl font-bold text-secondary-900 dark:text-white">
              {{ metrics()?.hitRate | percent:'1.0-0' }}
            </span>
            <span class="text-xs text-secondary-500 dark:text-secondary-400">Hit Rate</span>
          </div>
        </div>

        <!-- Legend and Details -->
        <div class="flex-1 w-full">
          <!-- Legend Items -->
          <div class="space-y-3">
            <div class="flex items-center justify-between">
              <div class="flex items-center gap-2">
                <span class="w-3 h-3 rounded-full bg-emerald-500"></span>
                <span class="text-sm text-secondary-700 dark:text-secondary-300">Cache Hits</span>
              </div>
              <span class="text-sm font-semibold text-secondary-900 dark:text-white">
                {{ metrics()?.cacheHits ?? 0 }}
              </span>
            </div>
            <div class="flex items-center justify-between">
              <div class="flex items-center gap-2">
                <span class="w-3 h-3 rounded-full bg-amber-500"></span>
                <span class="text-sm text-secondary-700 dark:text-secondary-300">Cache Misses</span>
              </div>
              <span class="text-sm font-semibold text-secondary-900 dark:text-white">
                {{ metrics()?.cacheMisses ?? 0 }}
              </span>
            </div>
          </div>

          <!-- Progress Bar -->
          <div class="mt-4">
            <div class="flex items-center justify-between text-xs text-secondary-500 dark:text-secondary-400 mb-1">
              <span>Hit Ratio</span>
              <span>{{ metrics()?.hitRate | percent:'1.1-1' }}</span>
            </div>
            <div class="h-2 bg-secondary-200 dark:bg-secondary-700 rounded-full overflow-hidden">
              <div
                class="h-full bg-gradient-to-r from-emerald-400 to-emerald-600 transition-all duration-500"
                [style.width.%]="hitRatePercentage()"
              ></div>
            </div>
          </div>

          <!-- Performance Tips -->
          @if (showTip()) {
            <div class="mt-4 p-3 bg-secondary-50 dark:bg-secondary-700/50 rounded-lg">
              <div class="flex items-start gap-2">
                <svg class="w-4 h-4 text-primary-500 mt-0.5 flex-shrink-0" fill="none" stroke="currentColor" viewBox="0 0 24 24">
                  <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2"
                        d="M13 16h-1v-4h-1m1-4h.01M21 12a9 9 0 11-18 0 9 9 0 0118 0z" />
                </svg>
                <p class="text-xs text-secondary-600 dark:text-secondary-300">
                  {{ performanceTip() }}
                </p>
              </div>
            </div>
          }
        </div>
      </div>
    </div>
  `,
  styles: [`
    :host {
      display: block;
    }
  `]
})
export class CacheStatsComponent implements AfterViewInit, OnChanges, OnDestroy {
  metrics = input<CacheMetrics | null>(null);

  @ViewChild('chartCanvas') chartCanvas!: ElementRef<HTMLCanvasElement>;

  private chart: Chart | null = null;

  hitRatePercentage = computed(() => {
    return (this.metrics()?.hitRate ?? 0) * 100;
  });

  statusIndicatorClass = computed(() => {
    const rate = this.metrics()?.hitRate ?? 0;
    if (rate >= 0.7) return 'bg-emerald-500';
    if (rate >= 0.4) return 'bg-amber-500';
    return 'bg-red-500';
  });

  statusText = computed(() => {
    const rate = this.metrics()?.hitRate ?? 0;
    if (rate >= 0.7) return 'Optimal';
    if (rate >= 0.4) return 'Moderate';
    return 'Needs Attention';
  });

  showTip = computed(() => {
    return (this.metrics()?.totalQueries ?? 0) > 0;
  });

  performanceTip = computed(() => {
    const rate = this.metrics()?.hitRate ?? 0;
    if (rate >= 0.7) {
      return 'Excellent! Your semantic cache is performing well. Similar queries are being efficiently served from cache.';
    }
    if (rate >= 0.4) {
      return 'Good performance. Consider using more consistent query patterns to improve cache utilization.';
    }
    return 'Low cache hit rate detected. This may indicate highly varied queries or a need to tune cache similarity thresholds.';
  });

  ngAfterViewInit(): void {
    this.createChart();
  }

  ngOnChanges(changes: SimpleChanges): void {
    if (changes['metrics'] && !changes['metrics'].firstChange) {
      this.updateChart();
    }
  }

  ngOnDestroy(): void {
    this.destroyChart();
  }

  private createChart(): void {
    if (!this.chartCanvas?.nativeElement || !this.metrics()) {
      return;
    }

    const ctx = this.chartCanvas.nativeElement.getContext('2d');
    if (!ctx) {
      return;
    }

    const m = this.metrics();
    const config = this.getChartConfig(m?.cacheHits ?? 0, m?.cacheMisses ?? 0);

    this.chart = new Chart(ctx, config);
  }

  private updateChart(): void {
    if (this.chart && this.metrics()) {
      const m = this.metrics();
      this.chart.data.datasets[0].data = [m?.cacheHits ?? 0, m?.cacheMisses ?? 0];
      this.chart.update();
    } else {
      this.destroyChart();
      setTimeout(() => this.createChart(), 0);
    }
  }

  private destroyChart(): void {
    if (this.chart) {
      this.chart.destroy();
      this.chart = null;
    }
  }

  private getChartConfig(hits: number, misses: number): ChartConfiguration<'doughnut'> {
    const options: ChartOptions<'doughnut'> = {
      responsive: true,
      maintainAspectRatio: true,
      cutout: '70%',
      plugins: {
        legend: {
          display: false,
        },
        tooltip: {
          backgroundColor: 'rgba(31, 41, 55, 0.95)',
          titleFont: {
            family: 'Inter, system-ui, sans-serif',
            size: 13,
            weight: 'bold',
          },
          bodyFont: {
            family: 'Inter, system-ui, sans-serif',
            size: 12,
          },
          padding: 12,
          cornerRadius: 8,
          displayColors: true,
          callbacks: {
            label: (context) => {
              const total = hits + misses;
              const value = context.raw as number;
              const percentage = total > 0 ? ((value / total) * 100).toFixed(1) : '0';
              return `${context.label}: ${value} (${percentage}%)`;
            },
          },
        },
      },
      animation: {
        duration: 750,
        easing: 'easeOutQuart',
      },
    };

    return {
      type: 'doughnut',
      data: {
        labels: ['Cache Hits', 'Cache Misses'],
        datasets: [
          {
            data: [hits, misses],
            backgroundColor: [
              'rgba(16, 185, 129, 0.8)', // emerald-500
              'rgba(245, 158, 11, 0.8)', // amber-500
            ],
            borderColor: [
              'rgba(16, 185, 129, 1)',
              'rgba(245, 158, 11, 1)',
            ],
            borderWidth: 2,
            hoverOffset: 4,
          },
        ],
      },
      options,
    };
  }
}
