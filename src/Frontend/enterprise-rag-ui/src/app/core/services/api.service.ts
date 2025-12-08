import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpErrorResponse, HttpHeaders } from '@angular/common/http';
import { Observable, throwError } from 'rxjs';
import { catchError, retry } from 'rxjs/operators';
import { environment } from '../../../environments/environment';

export interface ApiError {
  message: string;
  status: number;
  details?: unknown;
}

@Injectable({ providedIn: 'root' })
export class ApiService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = environment.apiUrl;

  private readonly defaultHeaders = new HttpHeaders({
    'Content-Type': 'application/json',
  });

  /**
   * Performs a GET request
   */
  get<T>(endpoint: string, options?: { headers?: HttpHeaders }): Observable<T> {
    const url = this.buildUrl(endpoint);
    return this.http.get<T>(url, {
      headers: options?.headers ?? this.defaultHeaders,
    }).pipe(
      retry({ count: 2, delay: 1000 }),
      catchError(this.handleError)
    );
  }

  /**
   * Performs a POST request
   */
  post<T>(endpoint: string, body: unknown, options?: { headers?: HttpHeaders }): Observable<T> {
    const url = this.buildUrl(endpoint);
    return this.http.post<T>(url, body, {
      headers: options?.headers ?? this.defaultHeaders,
    }).pipe(
      catchError(this.handleError)
    );
  }

  /**
   * Performs a PUT request
   */
  put<T>(endpoint: string, body: unknown, options?: { headers?: HttpHeaders }): Observable<T> {
    const url = this.buildUrl(endpoint);
    return this.http.put<T>(url, body, {
      headers: options?.headers ?? this.defaultHeaders,
    }).pipe(
      catchError(this.handleError)
    );
  }

  /**
   * Performs a DELETE request
   */
  delete<T>(endpoint: string, options?: { headers?: HttpHeaders }): Observable<T> {
    const url = this.buildUrl(endpoint);
    return this.http.delete<T>(url, {
      headers: options?.headers ?? this.defaultHeaders,
    }).pipe(
      catchError(this.handleError)
    );
  }

  /**
   * Creates an EventSource for SSE streaming
   */
  createEventSource(endpoint: string): EventSource {
    const url = this.buildUrl(endpoint);
    return new EventSource(url);
  }

  private buildUrl(endpoint: string): string {
    // Remove leading slash if present to avoid double slashes
    const cleanEndpoint = endpoint.startsWith('/') ? endpoint.slice(1) : endpoint;
    return `${this.baseUrl}/${cleanEndpoint}`;
  }

  private handleError(error: HttpErrorResponse): Observable<never> {
    let apiError: ApiError;

    if (error.error instanceof ErrorEvent) {
      // Client-side or network error
      apiError = {
        message: 'A network error occurred. Please check your connection.',
        status: 0,
        details: error.error.message,
      };
    } else {
      // Backend error
      apiError = {
        message: error.error?.message || this.getErrorMessage(error.status),
        status: error.status,
        details: error.error,
      };
    }

    console.error('API Error:', apiError);
    return throwError(() => apiError);
  }

  private getErrorMessage(status: number): string {
    switch (status) {
      case 400:
        return 'Bad request. Please check your input.';
      case 401:
        return 'Unauthorized. Please log in again.';
      case 403:
        return 'Access denied.';
      case 404:
        return 'Resource not found.';
      case 429:
        return 'Too many requests. Please wait a moment.';
      case 500:
        return 'Server error. Please try again later.';
      case 503:
        return 'Service unavailable. Please try again later.';
      default:
        return 'An unexpected error occurred.';
    }
  }
}
