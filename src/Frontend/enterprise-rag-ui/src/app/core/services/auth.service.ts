import { Injectable, signal, computed } from '@angular/core';

/**
 * Stub authentication service
 * In a real application, this would integrate with Azure AD/Entra ID
 * or another identity provider
 */

export interface User {
  id: string;
  email: string;
  name: string;
  avatar?: string;
  roles: string[];
}

@Injectable({ providedIn: 'root' })
export class AuthService {
  // Signals for reactive state
  private readonly _user = signal<User | null>(null);
  private readonly _isAuthenticated = signal<boolean>(false);
  private readonly _isLoading = signal<boolean>(false);

  // Public readonly signals
  readonly user = this._user.asReadonly();
  readonly isAuthenticated = this._isAuthenticated.asReadonly();
  readonly isLoading = this._isLoading.asReadonly();

  // Computed values
  readonly userName = computed(() => this._user()?.name ?? 'Guest');
  readonly userInitials = computed(() => {
    const name = this._user()?.name ?? 'G';
    return name.split(' ')
      .map(part => part[0])
      .join('')
      .toUpperCase()
      .slice(0, 2);
  });

  constructor() {
    // Auto-login with mock user for development
    this.loginWithMockUser();
  }

  /**
   * Mock login for development
   */
  private loginWithMockUser(): void {
    const mockUser: User = {
      id: 'user-001',
      email: 'demo@enterprise.com',
      name: 'Demo User',
      roles: ['user', 'admin'],
    };

    this._user.set(mockUser);
    this._isAuthenticated.set(true);
  }

  /**
   * Login method (stub)
   * In production, this would redirect to Azure AD login
   */
  login(): Promise<void> {
    this._isLoading.set(true);

    return new Promise((resolve) => {
      setTimeout(() => {
        this.loginWithMockUser();
        this._isLoading.set(false);
        resolve();
      }, 500);
    });
  }

  /**
   * Logout method (stub)
   */
  logout(): Promise<void> {
    this._isLoading.set(true);

    return new Promise((resolve) => {
      setTimeout(() => {
        this._user.set(null);
        this._isAuthenticated.set(false);
        this._isLoading.set(false);
        resolve();
      }, 300);
    });
  }

  /**
   * Check if user has a specific role
   */
  hasRole(role: string): boolean {
    return this._user()?.roles.includes(role) ?? false;
  }

  /**
   * Check if user has any of the specified roles
   */
  hasAnyRole(roles: string[]): boolean {
    const userRoles = this._user()?.roles ?? [];
    return roles.some(role => userRoles.includes(role));
  }

  /**
   * Get access token (stub)
   * In production, this would return the actual JWT token
   */
  getAccessToken(): string | null {
    if (!this._isAuthenticated()) {
      return null;
    }
    // Return a mock token for development
    return 'mock-jwt-token-for-development';
  }
}
