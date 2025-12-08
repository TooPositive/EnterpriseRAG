import {
  Component,
  input,
  output,
  ElementRef,
  ViewChild,
  AfterViewChecked,
  OnChanges,
  SimpleChanges,
} from '@angular/core';
import { CommonModule } from '@angular/common';
import { ChatMessage, UIAction } from '../../../../core/models';
import { MessageBubbleComponent } from '../message-bubble/message-bubble.component';

/**
 * Message List Component
 *
 * Displays the list of chat messages with auto-scroll functionality.
 * Includes empty state with suggestions for new conversations.
 */
@Component({
  selector: 'app-message-list',
  standalone: true,
  imports: [CommonModule, MessageBubbleComponent],
  template: `
    <div
      #scrollContainer
      class="flex-1 overflow-y-auto p-4 space-y-4"
    >
      @if (messages().length === 0) {
        <!-- Empty state -->
        <div class="flex flex-col items-center justify-center h-full text-center">
          <div class="w-16 h-16 mb-4 rounded-full bg-primary-100 dark:bg-primary-900 flex items-center justify-center">
            <svg class="w-8 h-8 text-primary-500" fill="none" stroke="currentColor" viewBox="0 0 24 24">
              <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2"
                    d="M8 12h.01M12 12h.01M16 12h.01M21 12c0 4.418-4.03 8-9 8a9.863 9.863 0 01-4.255-.949L3 20l1.395-3.72C3.512 15.042 3 13.574 3 12c0-4.418 4.03-8 9-8s9 3.582 9 8z" />
            </svg>
          </div>
          <h3 class="text-lg font-semibold text-secondary-700 dark:text-secondary-300 mb-2">
            Start a Conversation
          </h3>
          <p class="text-secondary-500 dark:text-secondary-400 max-w-sm">
            Ask questions about your documents, get insights from your data, or request actions.
          </p>
          <div class="mt-6 flex flex-wrap gap-2 justify-center">
            @for (suggestion of suggestions; track suggestion) {
              <button
                class="px-3 py-1.5 text-sm bg-secondary-100 dark:bg-secondary-800 text-secondary-700 dark:text-secondary-300 rounded-full hover:bg-secondary-200 dark:hover:bg-secondary-700 transition-colors"
                (click)="suggestionClicked.emit(suggestion)"
              >
                {{ suggestion }}
              </button>
            }
          </div>
        </div>
      } @else {
        <!-- Messages -->
        @for (message of messages(); track message.id) {
          <app-message-bubble
            [message]="message"
            (messageCopied)="messageCopied.emit()"
            (actionClicked)="actionClicked.emit($event)"
          />
        }

        <!-- Scroll anchor -->
        <div #scrollAnchor></div>
      }
    </div>
  `,
  styles: [`
    :host {
      display: flex;
      flex-direction: column;
      flex: 1;
      min-height: 0;
    }
  `]
})
export class MessageListComponent implements AfterViewChecked, OnChanges {
  messages = input.required<ChatMessage[]>();

  suggestionClicked = output<string>();
  messageCopied = output<void>();
  actionClicked = output<UIAction>();

  @ViewChild('scrollContainer') scrollContainer!: ElementRef<HTMLDivElement>;
  @ViewChild('scrollAnchor') scrollAnchor!: ElementRef<HTMLDivElement>;

  suggestions = [
    'What is our refund policy?',
    'Show Q4 revenue by segment as a chart',
    'Show top sales performers in a table',
    'Show key Q4 KPIs as cards',
  ];

  private shouldScrollToBottom = true;

  ngOnChanges(changes: SimpleChanges): void {
    if (changes['messages']) {
      this.shouldScrollToBottom = true;
    }
  }

  ngAfterViewChecked(): void {
    if (this.shouldScrollToBottom) {
      this.scrollToBottom();
      this.shouldScrollToBottom = false;
    }
  }

  private scrollToBottom(): void {
    if (this.scrollAnchor?.nativeElement) {
      this.scrollAnchor.nativeElement.scrollIntoView({ behavior: 'smooth' });
    }
  }
}
