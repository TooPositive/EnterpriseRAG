import {
  Component,
  input,
  ElementRef,
  ViewChild,
  AfterViewInit,
  OnChanges,
  SimpleChanges,
  OnDestroy,
} from '@angular/core';
import { CommonModule } from '@angular/common';
import { Chart, ChartConfiguration, ChartType, registerables } from 'chart.js';
import { ChartData } from '../../../core/models';

// Register all Chart.js components
Chart.register(...registerables);

/**
 * Generative UI Chart Component
 *
 * Renders charts dynamically based on data from the backend.
 * Supports bar, line, pie, and doughnut chart types.
 */
@Component({
  selector: 'app-gen-chart',
  standalone: true,
  imports: [CommonModule],
  template: `
    <div class="gen-chart-container">
      @if (data().title) {
        <h3 class="text-lg font-semibold text-secondary-800 dark:text-secondary-200 mb-4">
          {{ data().title }}
        </h3>
      }
      <div class="chart-wrapper" [style.height.px]="chartHeight">
        <canvas #chartCanvas width="600" height="300"></canvas>
      </div>
    </div>
  `,
  styles: [`
    :host {
      display: block;
    }

    .gen-chart-container {
      @apply p-4 bg-white dark:bg-secondary-800 rounded-lg;
    }

    .chart-wrapper {
      position: relative;
      width: 100%;
      min-height: 250px;
    }

    .chart-wrapper canvas {
      width: 100% !important;
      height: 100% !important;
    }
  `]
})
export class GenChartComponent implements AfterViewInit, OnChanges, OnDestroy {
  data = input.required<ChartData>();

  @ViewChild('chartCanvas') chartCanvas!: ElementRef<HTMLCanvasElement>;

  private chart: Chart | null = null;
  private readonly defaultColors = [
    'rgba(59, 130, 246, 0.8)',   // primary-500
    'rgba(99, 102, 241, 0.8)',   // accent-500
    'rgba(16, 185, 129, 0.8)',   // emerald-500
    'rgba(245, 158, 11, 0.8)',   // amber-500
    'rgba(239, 68, 68, 0.8)',    // red-500
    'rgba(139, 92, 246, 0.8)',   // violet-500
    'rgba(236, 72, 153, 0.8)',   // pink-500
    'rgba(20, 184, 166, 0.8)',   // teal-500
  ];

  private readonly defaultBorderColors = [
    'rgba(59, 130, 246, 1)',
    'rgba(99, 102, 241, 1)',
    'rgba(16, 185, 129, 1)',
    'rgba(245, 158, 11, 1)',
    'rgba(239, 68, 68, 1)',
    'rgba(139, 92, 246, 1)',
    'rgba(236, 72, 153, 1)',
    'rgba(20, 184, 166, 1)',
  ];

  get chartHeight(): number {
    const chartType = this.data()?.chartType;
    return chartType === 'pie' || chartType === 'doughnut' ? 300 : 250;
  }

  ngAfterViewInit(): void {
    // Delay chart creation to ensure canvas is properly sized
    setTimeout(() => this.createChart(), 50);
  }

  ngOnChanges(changes: SimpleChanges): void {
    if (changes['data']) {
      // Always update chart when data changes (including first change after view init)
      if (this.chartCanvas?.nativeElement) {
        this.updateChart();
      }
    }
  }

  ngOnDestroy(): void {
    this.destroyChart();
  }

  private createChart(): void {
    if (!this.chartCanvas?.nativeElement) {
      return;
    }

    const chartData = this.data();
    if (!chartData?.labels?.length || !chartData?.datasets?.length) {
      return;
    }

    const ctx = this.chartCanvas.nativeElement.getContext('2d');
    if (!ctx) {
      return;
    }

    // Destroy existing chart first
    this.destroyChart();

    try {
      const config = this.getChartConfig(chartData);
      this.chart = new Chart(ctx, config);
    } catch (error) {
      console.error('GenChart: Error creating chart', error);
    }
  }

  private updateChart(): void {
    this.destroyChart();
    // Wait for next tick to ensure canvas is available
    setTimeout(() => this.createChart(), 0);
  }

  private destroyChart(): void {
    if (this.chart) {
      this.chart.destroy();
      this.chart = null;
    }
  }

  private getChartConfig(data: ChartData): ChartConfiguration {
    const chartType = this.mapChartType(data.chartType);
    const isPieOrDoughnut = chartType === 'pie' || chartType === 'doughnut';

    const datasets = data.datasets.map((dataset, index) => ({
      label: dataset.label,
      data: dataset.data,
      backgroundColor: dataset.backgroundColor || (isPieOrDoughnut
        ? this.defaultColors.slice(0, dataset.data.length)
        : this.defaultColors[index % this.defaultColors.length]),
      borderColor: dataset.borderColor || (isPieOrDoughnut
        ? this.defaultBorderColors.slice(0, dataset.data.length)
        : this.defaultBorderColors[index % this.defaultBorderColors.length]),
      borderWidth: dataset.borderWidth ?? (isPieOrDoughnut ? 2 : 2),
      tension: chartType === 'line' ? 0.4 : undefined,
      fill: chartType === 'line' ? false : undefined,
    }));

    return {
      type: chartType,
      data: {
        labels: data.labels,
        datasets,
      },
      options: {
        responsive: true,
        maintainAspectRatio: false,
        plugins: {
          legend: {
            position: isPieOrDoughnut ? 'right' : 'top',
            labels: {
              usePointStyle: true,
              padding: 16,
              font: {
                family: 'Inter, system-ui, sans-serif',
                size: 12,
              },
            },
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
          },
        },
        scales: isPieOrDoughnut ? undefined : {
          x: {
            grid: {
              display: false,
            },
            ticks: {
              font: {
                family: 'Inter, system-ui, sans-serif',
                size: 11,
              },
            },
          },
          y: {
            beginAtZero: true,
            grid: {
              color: 'rgba(156, 163, 175, 0.2)',
            },
            ticks: {
              font: {
                family: 'Inter, system-ui, sans-serif',
                size: 11,
              },
            },
          },
        },
        animation: {
          duration: 750,
          easing: 'easeOutQuart',
        },
      },
    };
  }

  private mapChartType(type: string): ChartType {
    switch (type) {
      case 'bar':
        return 'bar';
      case 'line':
        return 'line';
      case 'pie':
        return 'pie';
      case 'doughnut':
        return 'doughnut';
      default:
        return 'bar';
    }
  }
}
