import { Injectable, inject, signal, computed } from '@angular/core';
import { Observable } from 'rxjs';
import { finalize } from 'rxjs/operators';
import { ApiService } from './api.service';
import {
  ChatRequest,
  ChatResponse,
  ChatMessage,
  StreamToken,
  GenerativeUIPayload,
} from '../models/chat.models';
import { environment } from '../../../environments/environment';

/**
 * Chat Service
 *
 * Handles all chat-related operations including:
 * - Sending messages via HTTP POST
 * - Streaming messages via SSE (Server-Sent Events)
 * - Managing conversation state with signals
 */
@Injectable({ providedIn: 'root' })
export class ChatService {
  private readonly api = inject(ApiService);

  // Signals for reactive state
  private readonly _messages = signal<ChatMessage[]>([]);
  private readonly _loading = signal<boolean>(false);
  private readonly _currentConversationId = signal<string | null>(null);
  private readonly _error = signal<string | null>(null);
  private readonly _streamingText = signal<string>('');
  private readonly _isStreamingMode = signal<boolean>(false);

  // Public readonly signals
  readonly messages = this._messages.asReadonly();
  readonly loading = this._loading.asReadonly();
  readonly currentConversationId = this._currentConversationId.asReadonly();
  readonly error = this._error.asReadonly();
  readonly streamingText = this._streamingText.asReadonly();
  readonly isStreamingMode = this._isStreamingMode.asReadonly();

  // Computed values
  readonly hasMessages = computed(() => this._messages().length > 0);
  readonly lastMessage = computed(() => {
    const msgs = this._messages();
    return msgs.length > 0 ? msgs[msgs.length - 1] : null;
  });
  readonly isCurrentlyStreaming = computed(() => {
    const lastMsg = this.lastMessage();
    return lastMsg?.isStreaming ?? false;
  });

  /**
   * Toggle streaming mode on/off
   */
  toggleStreamingMode(): void {
    this._isStreamingMode.update(v => !v);
  }

  /**
   * Set streaming mode explicitly
   */
  setStreamingMode(enabled: boolean): void {
    this._isStreamingMode.set(enabled);
  }

  /**
   * Sends a message and receives a response (non-streaming)
   */
  sendMessage(message: string): Observable<ChatResponse> {
    if (!message.trim()) {
      throw new Error('Message cannot be empty');
    }

    this._loading.set(true);
    this._error.set(null);

    // Add user message immediately
    const userMessage: ChatMessage = {
      id: crypto.randomUUID(),
      role: 'user',
      content: message,
      timestamp: new Date(),
    };
    this._messages.update(msgs => [...msgs, userMessage]);

    const request: ChatRequest = {
      message,
      conversationId: this._currentConversationId() ?? undefined,
    };

    return new Observable<ChatResponse>(observer => {
      this.api.post<ChatResponse>('chat', request).pipe(
        finalize(() => this._loading.set(false))
      ).subscribe({
        next: (response) => {
          // Update conversation ID
          this._currentConversationId.set(response.conversationId);

          // Add assistant message
          const assistantMessage: ChatMessage = {
            id: crypto.randomUUID(),
            role: 'assistant',
            content: response.message,
            timestamp: new Date(),
            ui: response.ui,
            sources: response.sources,
            metrics: response.metrics,
          };
          this._messages.update(msgs => [...msgs, assistantMessage]);

          observer.next(response);
          observer.complete();
        },
        error: (err) => {
          this._error.set(err.message || 'Failed to send message');
          observer.error(err);
        },
      });
    });
  }

  /**
   * Streams a message response using SSE (Server-Sent Events)
   * Returns an Observable that emits each token as it arrives
   */
  streamMessage(message: string): Observable<StreamToken> {
    if (!message.trim()) {
      throw new Error('Message cannot be empty');
    }

    this._loading.set(true);
    this._error.set(null);
    this._streamingText.set('');

    // Add user message immediately
    const userMessage: ChatMessage = {
      id: crypto.randomUUID(),
      role: 'user',
      content: message,
      timestamp: new Date(),
    };
    this._messages.update(msgs => [...msgs, userMessage]);

    // Add placeholder for assistant message
    const assistantMessageId = crypto.randomUUID();
    const assistantMessage: ChatMessage = {
      id: assistantMessageId,
      role: 'assistant',
      content: '',
      timestamp: new Date(),
      isStreaming: true,
    };
    this._messages.update(msgs => [...msgs, assistantMessage]);

    return new Observable<StreamToken>(observer => {
      const conversationId = this._currentConversationId();
      const params = new URLSearchParams({ message });
      if (conversationId) {
        params.set('conversationId', conversationId);
      }

      const url = `${environment.apiUrl}/chat/stream?${params.toString()}`;
      const eventSource = new EventSource(url);

      let fullContent = '';
      let finalResponse: ChatResponse | undefined;

      eventSource.onmessage = (event) => {
        try {
          const data = event.data;

          // Check for completion signal
          if (data === '[DONE]') {
            eventSource.close();
            this._loading.set(false);

            // Update message to mark streaming complete with final data
            this._messages.update(msgs =>
              msgs.map(msg =>
                msg.id === assistantMessageId
                  ? {
                      ...msg,
                      content: fullContent,
                      isStreaming: false,
                      ui: finalResponse?.ui,
                      sources: finalResponse?.sources,
                      metrics: finalResponse?.metrics,
                    }
                  : msg
              )
            );

            observer.next({
              token: '',
              isComplete: true,
              finalResponse,
            });
            observer.complete();
            return;
          }

          // Try to parse as JSON (for structured responses)
          let parsedData: { token?: string; finalResponse?: ChatResponse } | null = null;
          try {
            parsedData = JSON.parse(data);
          } catch {
            // Not JSON, treat as raw token
            parsedData = null;
          }

          if (parsedData) {
            // Structured SSE message
            if (parsedData.token) {
              fullContent += parsedData.token;
              this._streamingText.set(fullContent);

              // Update the assistant message content
              this._messages.update(msgs =>
                msgs.map(msg =>
                  msg.id === assistantMessageId
                    ? { ...msg, content: fullContent }
                    : msg
                )
              );

              observer.next({
                token: parsedData.token,
                isComplete: false,
              });
            }

            if (parsedData.finalResponse) {
              finalResponse = parsedData.finalResponse;
              if (finalResponse.conversationId) {
                this._currentConversationId.set(finalResponse.conversationId);
              }
            }
          } else {
            // Raw token
            fullContent += data;
            this._streamingText.set(fullContent);

            // Update the assistant message content
            this._messages.update(msgs =>
              msgs.map(msg =>
                msg.id === assistantMessageId
                  ? { ...msg, content: fullContent }
                  : msg
              )
            );

            observer.next({
              token: data,
              isComplete: false,
            });
          }
        } catch (parseError) {
          console.error('Error processing SSE message:', parseError);
        }
      };

      eventSource.onerror = (error) => {
        eventSource.close();
        this._loading.set(false);

        // Check if it was a graceful close
        if (eventSource.readyState === EventSource.CLOSED && fullContent) {
          // Connection closed after receiving data, likely normal completion
          this._messages.update(msgs =>
            msgs.map(msg =>
              msg.id === assistantMessageId
                ? { ...msg, content: fullContent, isStreaming: false }
                : msg
            )
          );
          observer.complete();
          return;
        }

        this._error.set('Stream connection failed. Please try again.');

        // Update message to mark streaming failed
        this._messages.update(msgs =>
          msgs.map(msg =>
            msg.id === assistantMessageId
              ? { ...msg, isStreaming: false }
              : msg
          )
        );

        observer.error(error);
      };

      // Cleanup on unsubscribe
      return () => {
        eventSource.close();
      };
    });
  }

  /**
   * Smart send method that uses streaming or non-streaming based on mode
   */
  send(message: string): Observable<ChatResponse | StreamToken> {
    if (this._isStreamingMode()) {
      return this.streamMessage(message);
    }
    return this.sendMessage(message);
  }

  /**
   * Update a specific message's UI payload (for dynamic updates)
   */
  updateMessageUI(messageId: string, ui: GenerativeUIPayload): void {
    this._messages.update(msgs =>
      msgs.map(msg =>
        msg.id === messageId
          ? { ...msg, ui }
          : msg
      )
    );
  }

  /**
   * Clears all messages and resets the conversation
   */
  clearMessages(): void {
    this._messages.set([]);
    this._currentConversationId.set(null);
    this._error.set(null);
    this._streamingText.set('');
  }

  /**
   * Starts a new conversation
   */
  newConversation(): void {
    this.clearMessages();
  }

  /**
   * Clears any error state
   */
  clearError(): void {
    this._error.set(null);
  }

  /**
   * Retry sending the last user message
   */
  retryLastMessage(): void {
    const messages = this._messages();
    const lastUserMessage = [...messages].reverse().find(m => m.role === 'user');

    if (lastUserMessage) {
      // Remove the last assistant message if it exists and had an error
      const lastMessage = messages[messages.length - 1];
      if (lastMessage.role === 'assistant') {
        this._messages.update(msgs => msgs.slice(0, -1));
      }
      // Also remove the user message as sendMessage will re-add it
      this._messages.update(msgs => msgs.slice(0, -1));

      // Use the smart send method
      this.send(lastUserMessage.content).subscribe();
    }
  }

  /**
   * Cancel ongoing streaming (if any)
   */
  cancelStreaming(): void {
    // This will be called by the component when it unsubscribes
    // The cleanup function in streamMessage handles the actual cancellation
    this._loading.set(false);
    this._streamingText.set('');

    // Mark any streaming messages as complete
    this._messages.update(msgs =>
      msgs.map(msg =>
        msg.isStreaming ? { ...msg, isStreaming: false } : msg
      )
    );
  }
}
