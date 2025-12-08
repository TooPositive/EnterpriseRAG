import {
  Component,
  input,
  output,
  ElementRef,
  ViewChild,
  AfterViewInit,
} from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';

@Component({
  selector: 'app-message-input',
  standalone: true,
  imports: [CommonModule, FormsModule],
  template: `
    <div class="border-t border-secondary-200 dark:border-secondary-700 bg-white dark:bg-secondary-800 p-4">
      <!-- Error message -->
      @if (error()) {
        <div class="mb-3 p-3 bg-red-50 dark:bg-red-900/20 border border-red-200 dark:border-red-800 rounded-lg flex items-center justify-between">
          <div class="flex items-center gap-2 text-red-700 dark:text-red-400 text-sm">
            <svg class="w-5 h-5" fill="none" stroke="currentColor" viewBox="0 0 24 24">
              <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2"
                    d="M12 8v4m0 4h.01M21 12a9 9 0 11-18 0 9 9 0 0118 0z" />
            </svg>
            {{ error() }}
          </div>
          <button
            class="text-red-500 hover:text-red-700 dark:hover:text-red-300"
            (click)="errorDismissed.emit()"
          >
            <svg class="w-4 h-4" fill="none" stroke="currentColor" viewBox="0 0 24 24">
              <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M6 18L18 6M6 6l12 12" />
            </svg>
          </button>
        </div>
      }

      <div class="flex gap-3 items-end">
        <!-- Input -->
        <div class="flex-1 relative">
          <textarea
            #inputField
            [(ngModel)]="inputValue"
            (keydown)="onKeyDown($event)"
            [disabled]="loading()"
            [placeholder]="placeholder()"
            rows="1"
            class="input resize-none min-h-[44px] max-h-[200px] pr-12"
            [class.opacity-50]="loading()"
          ></textarea>

          <!-- Character count -->
          @if (inputValue.length > 0) {
            <div class="absolute right-3 bottom-2 text-xs text-secondary-400">
              {{ inputValue.length }}
            </div>
          }
        </div>

        <!-- Send button -->
        <button
          (click)="send()"
          [disabled]="loading() || !inputValue.trim()"
          class="btn-primary h-[44px] px-4 flex items-center justify-center gap-2"
          [class.opacity-50]="loading() || !inputValue.trim()"
        >
          @if (loading()) {
            <svg class="w-5 h-5 animate-spin" fill="none" viewBox="0 0 24 24">
              <circle class="opacity-25" cx="12" cy="12" r="10" stroke="currentColor" stroke-width="4"></circle>
              <path class="opacity-75" fill="currentColor"
                    d="M4 12a8 8 0 018-8V0C5.373 0 0 5.373 0 12h4zm2 5.291A7.962 7.962 0 014 12H0c0 3.042 1.135 5.824 3 7.938l3-2.647z"></path>
            </svg>
            <span class="hidden sm:inline">Sending...</span>
          } @else {
            <svg class="w-5 h-5" fill="none" stroke="currentColor" viewBox="0 0 24 24">
              <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2"
                    d="M12 19l9 2-9-18-9 18 9-2zm0 0v-8" />
            </svg>
            <span class="hidden sm:inline">Send</span>
          }
        </button>
      </div>

      <!-- Hint -->
      <div class="mt-2 text-xs text-secondary-400 flex items-center justify-between">
        <span>Press <kbd class="px-1.5 py-0.5 bg-secondary-100 dark:bg-secondary-700 rounded text-secondary-500 dark:text-secondary-400">Ctrl</kbd> + <kbd class="px-1.5 py-0.5 bg-secondary-100 dark:bg-secondary-700 rounded text-secondary-500 dark:text-secondary-400">Enter</kbd> to send</span>
        @if (loading()) {
          <span class="text-primary-500">Processing your request...</span>
        }
      </div>
    </div>
  `,
  styles: [`
    textarea {
      field-sizing: content;
    }

    :host {
      display: block;
    }
  `]
})
export class MessageInputComponent implements AfterViewInit {
  loading = input<boolean>(false);
  error = input<string | null>(null);
  placeholder = input<string>('Type your message...');

  messageSent = output<string>();
  errorDismissed = output<void>();

  @ViewChild('inputField') inputField!: ElementRef<HTMLTextAreaElement>;

  inputValue = '';

  ngAfterViewInit(): void {
    this.focusInput();
  }

  onKeyDown(event: KeyboardEvent): void {
    // Send on Ctrl+Enter or Cmd+Enter
    if (event.key === 'Enter' && (event.ctrlKey || event.metaKey)) {
      event.preventDefault();
      this.send();
    }
  }

  send(): void {
    const message = this.inputValue.trim();
    if (message && !this.loading()) {
      this.messageSent.emit(message);
      this.inputValue = '';
      this.focusInput();
    }
  }

  focusInput(): void {
    setTimeout(() => {
      this.inputField?.nativeElement?.focus();
    }, 0);
  }

  /**
   * Public method to set input value (for suggestions)
   */
  setInputValue(value: string): void {
    this.inputValue = value;
    this.focusInput();
  }
}
