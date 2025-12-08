import { Component, inject, ViewChild, OnDestroy } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterLink } from '@angular/router';
import { Subscription } from 'rxjs';
import { ChatService } from '../../core/services/chat.service';
import { AuthService } from '../../core/services/auth.service';
import { MessageListComponent } from './components/message-list/message-list.component';
import { MessageInputComponent } from './components/message-input/message-input.component';
import { UIAction } from '../../core/models';

/**
 * Main Chat Component
 *
 * Orchestrates the chat interface including:
 * - Message display and input
 * - Streaming mode toggle
 * - User notifications
 * - Action handling from Generative UI
 */
@Component({
  selector: 'app-chat',
  standalone: true,
  imports: [CommonModule, RouterLink, MessageListComponent, MessageInputComponent],
  template: `
    <div class="flex flex-col h-screen bg-secondary-50 dark:bg-secondary-900">
      <!-- Header -->
      <header class="flex-none border-b border-secondary-200 dark:border-secondary-700 bg-white dark:bg-secondary-800 px-4 py-3">
        <div class="flex items-center justify-between max-w-5xl mx-auto">
          <div class="flex items-center gap-3">
            <div class="w-10 h-10 rounded-xl bg-gradient-to-br from-primary-500 to-accent-500 flex items-center justify-center">
              <svg class="w-6 h-6 text-white" fill="none" stroke="currentColor" viewBox="0 0 24 24">
                <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2"
                      d="M9.75 17L9 20l-1 1h8l-1-1-.75-3M3 13h18M5 17h14a2 2 0 002-2V5a2 2 0 00-2-2H5a2 2 0 00-2 2v10a2 2 0 002 2z" />
              </svg>
            </div>
            <div>
              <h1 class="text-lg font-semibold text-secondary-900 dark:text-white">
                Nexus.AI Operations
              </h1>
              <p class="text-xs text-secondary-500 dark:text-secondary-400">
                Enterprise RAG Assistant
              </p>
            </div>
          </div>

          <div class="flex items-center gap-2">
            <!-- Dashboard link -->
            <a
              routerLink="/dashboard"
              class="flex items-center gap-2 px-3 py-1.5 rounded-lg text-sm text-secondary-600 dark:text-secondary-300 bg-secondary-100 dark:bg-secondary-700 hover:bg-secondary-200 dark:hover:bg-secondary-600 transition-all duration-200"
              title="View Dashboard"
            >
              <svg class="w-4 h-4" fill="none" stroke="currentColor" viewBox="0 0 24 24">
                <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2"
                      d="M9 19v-6a2 2 0 00-2-2H5a2 2 0 00-2 2v6a2 2 0 002 2h2a2 2 0 002-2zm0 0V9a2 2 0 012-2h2a2 2 0 012 2v10m-6 0a2 2 0 002 2h2a2 2 0 002-2m0 0V5a2 2 0 012-2h2a2 2 0 012 2v14a2 2 0 01-2 2h-2a2 2 0 01-2-2z" />
              </svg>
              <span class="hidden sm:inline">Dashboard</span>
            </a>

            <!-- Streaming mode toggle -->
            <div class="flex items-center gap-2 mr-2">
              <button
                (click)="toggleStreamingMode()"
                class="flex items-center gap-2 px-3 py-1.5 rounded-lg text-sm transition-all duration-200"
                [class.bg-primary-100]="chatService.isStreamingMode()"
                [class.text-primary-700]="chatService.isStreamingMode()"
                [class.dark:bg-primary-900]="chatService.isStreamingMode()"
                [class.dark:text-primary-300]="chatService.isStreamingMode()"
                [class.bg-secondary-100]="!chatService.isStreamingMode()"
                [class.text-secondary-600]="!chatService.isStreamingMode()"
                [class.dark:bg-secondary-700]="!chatService.isStreamingMode()"
                [class.dark:text-secondary-300]="!chatService.isStreamingMode()"
                [class.hover:bg-primary-200]="chatService.isStreamingMode()"
                [class.dark:hover:bg-primary-800]="chatService.isStreamingMode()"
                [class.hover:bg-secondary-200]="!chatService.isStreamingMode()"
                [class.dark:hover:bg-secondary-600]="!chatService.isStreamingMode()"
                title="Toggle streaming mode"
              >
                <svg
                  class="w-4 h-4"
                  [class.animate-pulse]="chatService.isCurrentlyStreaming()"
                  fill="none" stroke="currentColor" viewBox="0 0 24 24"
                >
                  <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2"
                        d="M13 10V3L4 14h7v7l9-11h-7z" />
                </svg>
                <span class="hidden sm:inline">
                  {{ chatService.isStreamingMode() ? 'Streaming' : 'Standard' }}
                </span>
              </button>
            </div>

            <!-- New Chat button -->
            <button
              (click)="newConversation()"
              class="btn-ghost px-3 py-2 text-sm flex items-center gap-2"
              [disabled]="!chatService.hasMessages()"
            >
              <svg class="w-4 h-4" fill="none" stroke="currentColor" viewBox="0 0 24 24">
                <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2"
                      d="M12 4v16m8-8H4" />
              </svg>
              <span class="hidden sm:inline">New Chat</span>
            </button>

            <!-- User menu -->
            <div class="flex items-center gap-2 pl-2 border-l border-secondary-200 dark:border-secondary-700">
              <div class="w-8 h-8 rounded-full bg-primary-500 flex items-center justify-center text-white text-sm font-medium">
                {{ authService.userInitials() }}
              </div>
              <span class="hidden sm:inline text-sm text-secondary-700 dark:text-secondary-300">
                {{ authService.userName() }}
              </span>
            </div>
          </div>
        </div>
      </header>

      <!-- Main content -->
      <main class="flex-1 flex flex-col min-h-0 max-w-5xl mx-auto w-full">
        <!-- Message list -->
        <app-message-list
          [messages]="chatService.messages()"
          (suggestionClicked)="onSuggestionClicked($event)"
          (messageCopied)="onMessageCopied()"
          (actionClicked)="onActionClicked($event)"
        />

        <!-- Input -->
        <app-message-input
          #messageInput
          [loading]="chatService.loading()"
          [error]="chatService.error()"
          [placeholder]="getPlaceholder()"
          (messageSent)="onMessageSent($event)"
          (errorDismissed)="chatService.clearError()"
        />
      </main>

      <!-- Toast notification -->
      @if (showToast) {
        <div
          class="fixed bottom-24 left-1/2 transform -translate-x-1/2 px-4 py-2 bg-secondary-800 text-white text-sm rounded-lg shadow-lg animate-fade-in z-50"
        >
          {{ toastMessage }}
        </div>
      }
    </div>
  `,
  styles: [`
    :host {
      display: block;
      height: 100vh;
    }
  `]
})
export class ChatComponent implements OnDestroy {
  readonly chatService = inject(ChatService);
  readonly authService = inject(AuthService);

  @ViewChild('messageInput') messageInput!: MessageInputComponent;

  showToast = false;
  toastMessage = '';
  private currentSubscription: Subscription | null = null;

  ngOnDestroy(): void {
    // Clean up any active subscriptions
    this.currentSubscription?.unsubscribe();
  }

  onMessageSent(message: string): void {
    // Cancel any existing subscription
    this.currentSubscription?.unsubscribe();

    // Use the smart send method that respects streaming mode
    this.currentSubscription = this.chatService.send(message).subscribe({
      error: (err) => {
        console.error('Failed to send message:', err);
      }
    });
  }

  onSuggestionClicked(suggestion: string): void {
    this.messageInput.setInputValue(suggestion);
  }

  onMessageCopied(): void {
    this.showNotification('Message copied to clipboard');
  }

  onActionClicked(action: UIAction): void {
    switch (action.actionType) {
      case 'prompt':
        // Send the prompt value as a new message
        this.messageInput.setInputValue(action.value);
        this.showNotification('Suggestion added to input');
        break;
      case 'link':
        // Link handling is done in the gen-ui-renderer
        break;
      case 'function':
        // Function calls could trigger backend operations
        this.showNotification(`Function "${action.label}" triggered`);
        break;
    }
  }

  newConversation(): void {
    // Cancel any ongoing streaming
    this.currentSubscription?.unsubscribe();
    this.chatService.cancelStreaming();
    this.chatService.newConversation();
    this.showNotification('Started new conversation');
  }

  toggleStreamingMode(): void {
    this.chatService.toggleStreamingMode();
    const mode = this.chatService.isStreamingMode() ? 'Streaming' : 'Standard';
    this.showNotification(`Switched to ${mode} mode`);
  }

  getPlaceholder(): string {
    if (this.chatService.isStreamingMode()) {
      return 'Type your message... (streaming enabled)';
    }
    return 'Type your message...';
  }

  private showNotification(message: string): void {
    this.toastMessage = message;
    this.showToast = true;
    setTimeout(() => {
      this.showToast = false;
    }, 2000);
  }
}
