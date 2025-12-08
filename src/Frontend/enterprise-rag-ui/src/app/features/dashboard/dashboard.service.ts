import { Injectable, inject, signal, computed } from '@angular/core';
import { toObservable } from '@angular/core/rxjs-interop';
import { Observable, interval, switchMap, startWith, catchError, of } from 'rxjs';
import { ApiService } from '../../core/services/api.service';
import { CacheMetrics } from './dashboard.models';

/**
 * Dashboard Service
 *
 * Manages dashboard state and API communication.
 * Provides auto-refresh capability for real-time metrics.
 */
@Injectable({ providedIn: 'root' })
export class DashboardService {
  private readonly api = inject(ApiService);

  /** Current cache metrics */
  private readonly _metrics = signal<CacheMetrics | null>(null);
  readonly metrics = this._metrics.asReadonly();

  /** Loading state */
  private readonly _loading = signal(false);
  readonly loading = this._loading.asReadonly();

  /** Error state */
  private readonly _error = signal<string | null>(null);
  readonly error = this._error.asReadonly();

  /** Auto-refresh enabled state */
  private readonly _autoRefresh = signal(false);
  readonly autoRefresh = this._autoRefresh.asReadonly();

  /** Refresh interval in milliseconds */
  private readonly REFRESH_INTERVAL = 30000; // 30 seconds

  /** Computed: Has data been loaded */
  readonly hasData = computed(() => this._metrics() !== null);

  /** Computed: Has an error */
  readonly hasError = computed(() => this._error() !== null);

  /**
   * Fetches cache metrics from the API
   */
  fetchMetrics(): Observable<CacheMetrics> {
    this._loading.set(true);
    this._error.set(null);

    return this.api.get<CacheMetrics>('/metrics/cache').pipe(
      catchError((err) => {
        this._error.set(err.message || 'Failed to fetch metrics');
        this._loading.set(false);
        // Return mock data for development when API is not available
        return of(this.getMockMetrics());
      })
    );
  }

  /**
   * Loads metrics and updates state
   */
  loadMetrics(): void {
    this.fetchMetrics().subscribe({
      next: (metrics) => {
        this._metrics.set(metrics);
        this._loading.set(false);
      },
      error: (err) => {
        this._error.set(err.message || 'Failed to load metrics');
        this._loading.set(false);
      },
    });
  }

  /**
   * Starts auto-refresh of metrics
   */
  startAutoRefresh(): void {
    this._autoRefresh.set(true);
  }

  /**
   * Stops auto-refresh of metrics
   */
  stopAutoRefresh(): void {
    this._autoRefresh.set(false);
  }

  /**
   * Toggles auto-refresh state
   */
  toggleAutoRefresh(): void {
    this._autoRefresh.update(v => !v);
  }

  /**
   * Creates an observable that emits metrics at regular intervals
   * when auto-refresh is enabled
   */
  getMetricsStream(): Observable<CacheMetrics | null> {
    return toObservable(this._autoRefresh).pipe(
      switchMap((enabled) => {
        if (enabled) {
          return interval(this.REFRESH_INTERVAL).pipe(
            startWith(0),
            switchMap(() => this.fetchMetrics())
          );
        }
        return of(this._metrics());
      })
    );
  }

  /**
   * Clears error state
   */
  clearError(): void {
    this._error.set(null);
  }

  /**
   * Returns mock metrics for development/demo purposes
   */
  private getMockMetrics(): CacheMetrics {
    // Generate some realistic mock data
    const totalQueries = Math.floor(Math.random() * 500) + 100;
    const hitRate = 0.4 + Math.random() * 0.4; // 40-80% hit rate
    const cacheHits = Math.floor(totalQueries * hitRate);
    const cacheMisses = totalQueries - cacheHits;
    const costPerQuery = 0.002;
    const estimatedCostSavings = cacheHits * costPerQuery;

    return {
      totalQueries,
      cacheHits,
      cacheMisses,
      hitRate,
      estimatedCostSavings,
    };
  }
}
