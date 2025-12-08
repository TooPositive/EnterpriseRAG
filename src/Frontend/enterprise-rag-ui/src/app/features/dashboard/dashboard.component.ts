import { Component, inject, OnInit, OnDestroy } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterLink } from '@angular/router';
import { Subscription } from 'rxjs';
import { DashboardService } from './dashboard.service';
import { MetricsOverviewComponent } from './components/metrics-overview.component';
import { CostTrackerComponent } from './components/cost-tracker.component';
import { CacheStatsComponent } from './components/cache-stats.component';

/**
 * Main Dashboard Component
 *
 * Orchestrates the dashboard view including:
 * - Metrics overview cards
 * - Cache performance visualization
 * - Cost tracking and analysis
 * - Auto-refresh controls
 */
@Component({
  selector: 'app-dashboard',
  standalone: true,
  imports: [
    CommonModule,
    RouterLink,
    MetricsOverviewComponent,
    CostTrackerComponent,
    CacheStatsComponent,
  ],
  template: `
    <div class="min-h-screen bg-secondary-50 dark:bg-secondary-900">
      <!-- Header -->
      <header class="bg-white dark:bg-secondary-800 border-b border-secondary-200 dark:border-secondary-700">
        <div class="max-w-7xl mx-auto px-4 sm:px-6 lg:px-8">
          <div class="flex items-center justify-between h-16">
            <!-- Logo and Title -->
            <div class="flex items-center gap-3">
              <div class="w-10 h-10 rounded-xl bg-gradient-to-br from-primary-500 to-accent-500 flex items-center justify-center">
                <svg class="w-6 h-6 text-white" fill="none" stroke="currentColor" viewBox="0 0 24 24">
                  <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2"
                        d="M9 19v-6a2 2 0 00-2-2H5a2 2 0 00-2 2v6a2 2 0 002 2h2a2 2 0 002-2zm0 0V9a2 2 0 012-2h2a2 2 0 012 2v10m-6 0a2 2 0 002 2h2a2 2 0 002-2m0 0V5a2 2 0 012-2h2a2 2 0 012 2v14a2 2 0 01-2 2h-2a2 2 0 01-2-2z" />
                </svg>
              </div>
              <div>
                <h1 class="text-lg font-semibold text-secondary-900 dark:text-white">
                  Dashboard
                </h1>
                <p class="text-xs text-secondary-500 dark:text-secondary-400">
                  Nexus.AI Operations
                </p>
              </div>
            </div>

            <!-- Navigation -->
            <nav class="flex items-center gap-2">
              <a
                routerLink="/chat"
                class="px-4 py-2 text-sm font-medium text-secondary-700 dark:text-secondary-300 hover:bg-secondary-100 dark:hover:bg-secondary-700 rounded-lg transition-colors"
              >
                <span class="flex items-center gap-2">
                  <svg class="w-4 h-4" fill="none" stroke="currentColor" viewBox="0 0 24 24">
                    <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2"
                          d="M8 12h.01M12 12h.01M16 12h.01M21 12c0 4.418-4.03 8-9 8a9.863 9.863 0 01-4.255-.949L3 20l1.395-3.72C3.512 15.042 3 13.574 3 12c0-4.418 4.03-8 9-8s9 3.582 9 8z" />
                  </svg>
                  Chat
                </span>
              </a>
              <span class="px-4 py-2 text-sm font-medium text-primary-600 dark:text-primary-400 bg-primary-50 dark:bg-primary-900/30 rounded-lg">
                <span class="flex items-center gap-2">
                  <svg class="w-4 h-4" fill="none" stroke="currentColor" viewBox="0 0 24 24">
                    <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2"
                          d="M9 19v-6a2 2 0 00-2-2H5a2 2 0 00-2 2v6a2 2 0 002 2h2a2 2 0 002-2zm0 0V9a2 2 0 012-2h2a2 2 0 012 2v10m-6 0a2 2 0 002 2h2a2 2 0 002-2m0 0V5a2 2 0 012-2h2a2 2 0 012 2v14a2 2 0 01-2 2h-2a2 2 0 01-2-2z" />
                  </svg>
                  Dashboard
                </span>
              </span>
            </nav>
          </div>
        </div>
      </header>

      <!-- Main Content -->
      <main class="max-w-7xl mx-auto px-4 sm:px-6 lg:px-8 py-8">
        <!-- Page Header with Controls -->
        <div class="flex flex-col sm:flex-row sm:items-center sm:justify-between gap-4 mb-8">
          <div>
            <h2 class="text-2xl font-bold text-secondary-900 dark:text-white">
              System Metrics
            </h2>
            <p class="text-sm text-secondary-500 dark:text-secondary-400 mt-1">
              Monitor cache performance and cost analytics
            </p>
          </div>
          <div class="flex items-center gap-3">
            <!-- Auto-refresh toggle -->
            <button
              (click)="toggleAutoRefresh()"
              class="flex items-center gap-2 px-3 py-2 text-sm font-medium rounded-lg transition-colors"
              [ngClass]="{
                'bg-primary-100 text-primary-700 dark:bg-primary-900 dark:text-primary-300': dashboardService.autoRefresh(),
                'bg-secondary-100 text-secondary-600 dark:bg-secondary-700 dark:text-secondary-300': !dashboardService.autoRefresh()
              }"
            >
              <svg
                class="w-4 h-4"
                [ngClass]="{'animate-spin': dashboardService.autoRefresh()}"
                fill="none" stroke="currentColor" viewBox="0 0 24 24"
              >
                <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2"
                      d="M4 4v5h.582m15.356 2A8.001 8.001 0 004.582 9m0 0H9m11 11v-5h-.581m0 0a8.003 8.003 0 01-15.357-2m15.357 2H15" />
              </svg>
              <span>{{ dashboardService.autoRefresh() ? 'Auto-refresh On' : 'Auto-refresh Off' }}</span>
            </button>

            <!-- Manual refresh button -->
            @if (dashboardService.loading()) {
              <button
                [disabled]="true"
                class="flex items-center gap-2 px-4 py-2 text-sm font-medium bg-primary-600 text-white rounded-lg opacity-50 cursor-not-allowed"
              >
                <svg class="w-4 h-4 animate-spin" fill="none" viewBox="0 0 24 24">
                  <circle class="opacity-25" cx="12" cy="12" r="10" stroke="currentColor" stroke-width="4"></circle>
                  <path class="opacity-75" fill="currentColor" d="M4 12a8 8 0 018-8V0C5.373 0 0 5.373 0 12h4zm2 5.291A7.962 7.962 0 014 12H0c0 3.042 1.135 5.824 3 7.938l3-2.647z"></path>
                </svg>
                <span>Loading...</span>
              </button>
            } @else {
              <button
                (click)="refreshMetrics()"
                class="flex items-center gap-2 px-4 py-2 text-sm font-medium bg-primary-600 text-white rounded-lg hover:bg-primary-700 transition-colors"
              >
                <svg class="w-4 h-4" fill="none" stroke="currentColor" viewBox="0 0 24 24">
                  <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2"
                        d="M4 4v5h.582m15.356 2A8.001 8.001 0 004.582 9m0 0H9m11 11v-5h-.581m0 0a8.003 8.003 0 01-15.357-2m15.357 2H15" />
                </svg>
                <span>Refresh</span>
              </button>
            }
          </div>
        </div>

        <!-- Error Alert -->
        @if (dashboardService.hasError()) {
          <div class="mb-6 p-4 bg-red-50 dark:bg-red-900/20 border border-red-200 dark:border-red-800 rounded-lg">
            <div class="flex items-start gap-3">
              <svg class="w-5 h-5 text-red-600 dark:text-red-400 mt-0.5" fill="none" stroke="currentColor" viewBox="0 0 24 24">
                <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2"
                      d="M12 8v4m0 4h.01M21 12a9 9 0 11-18 0 9 9 0 0118 0z" />
              </svg>
              <div class="flex-1">
                <p class="text-sm font-medium text-red-800 dark:text-red-200">
                  Failed to load metrics
                </p>
                <p class="text-sm text-red-600 dark:text-red-300 mt-1">
                  {{ dashboardService.error() }}
                </p>
              </div>
              <button
                (click)="dashboardService.clearError()"
                class="text-red-500 hover:text-red-700 dark:text-red-400 dark:hover:text-red-200"
              >
                <svg class="w-5 h-5" fill="none" stroke="currentColor" viewBox="0 0 24 24">
                  <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M6 18L18 6M6 6l12 12" />
                </svg>
              </button>
            </div>
          </div>
        }

        <!-- Loading State -->
        @if (dashboardService.loading() && !dashboardService.hasData()) {
          <div class="flex items-center justify-center py-12">
            <div class="flex flex-col items-center gap-4">
              <svg class="w-10 h-10 text-primary-500 animate-spin" fill="none" viewBox="0 0 24 24">
                <circle class="opacity-25" cx="12" cy="12" r="10" stroke="currentColor" stroke-width="4"></circle>
                <path class="opacity-75" fill="currentColor" d="M4 12a8 8 0 018-8V0C5.373 0 0 5.373 0 12h4zm2 5.291A7.962 7.962 0 014 12H0c0 3.042 1.135 5.824 3 7.938l3-2.647z"></path>
              </svg>
              <p class="text-sm text-secondary-500 dark:text-secondary-400">Loading metrics...</p>
            </div>
          </div>
        } @else {
          <!-- Metrics Overview -->
          <section class="mb-8">
            <app-metrics-overview [metrics]="dashboardService.metrics()" />
          </section>

          <!-- Charts Grid -->
          <section class="grid grid-cols-1 lg:grid-cols-2 gap-6">
            <app-cache-stats [metrics]="dashboardService.metrics()" />
            <app-cost-tracker [metrics]="dashboardService.metrics()" />
          </section>
        }

        <!-- Footer Info -->
        <footer class="mt-8 pt-6 border-t border-secondary-200 dark:border-secondary-700">
          <div class="flex flex-col sm:flex-row sm:items-center sm:justify-between gap-2 text-xs text-secondary-500 dark:text-secondary-400">
            <p>
              Last updated: {{ lastUpdated | date:'medium' }}
            </p>
            <p>
              Refresh interval: 30 seconds when auto-refresh is enabled
            </p>
          </div>
        </footer>
      </main>
    </div>
  `,
  styles: [`
    :host {
      display: block;
    }
  `]
})
export class DashboardComponent implements OnInit, OnDestroy {
  readonly dashboardService = inject(DashboardService);

  lastUpdated = new Date();
  private metricsSubscription?: Subscription;
  private refreshSubscription?: Subscription;

  ngOnInit(): void {
    // Load initial metrics
    this.dashboardService.loadMetrics();
    this.lastUpdated = new Date();

    // Subscribe to auto-refresh stream
    this.metricsSubscription = this.dashboardService.getMetricsStream().subscribe(() => {
      this.lastUpdated = new Date();
    });
  }

  ngOnDestroy(): void {
    this.metricsSubscription?.unsubscribe();
    this.refreshSubscription?.unsubscribe();
    this.dashboardService.stopAutoRefresh();
  }

  refreshMetrics(): void {
    this.dashboardService.loadMetrics();
    this.lastUpdated = new Date();
  }

  toggleAutoRefresh(): void {
    this.dashboardService.toggleAutoRefresh();
  }
}
