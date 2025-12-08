import { Component, input, output, OnInit, OnChanges, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormBuilder, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { FormData, UIAction } from '../../../core/models';

/**
 * Generative UI Form Component
 *
 * Dynamically renders forms based on field definitions from the backend.
 * Supports text, number, email, select, and textarea field types.
 *
 * Features:
 * - Reactive forms with validation
 * - Dynamic field rendering
 * - Required field validation
 * - Accessible labels and error messages
 * - Responsive design with Tailwind
 */
@Component({
  selector: 'app-gen-form',
  standalone: true,
  imports: [CommonModule, ReactiveFormsModule],
  template: `
    @if (data(); as formData) {
      <div class="gen-form p-4">
        <!-- Form Title -->
        @if (formData.title) {
          <h3 class="text-lg font-semibold text-secondary-900 dark:text-secondary-100 mb-4">
            {{ formData.title }}
          </h3>
        }

        <form [formGroup]="form" (ngSubmit)="onSubmit()" class="space-y-4">
          @for (field of formData.fields; track field.name) {
            <div class="form-field">
              <!-- Label -->
              <label
                [for]="field.name"
                class="block text-sm font-medium text-secondary-700 dark:text-secondary-300 mb-1"
              >
                {{ field.label }}
                @if (field.required) {
                  <span class="text-red-500 ml-1">*</span>
                }
              </label>

              <!-- Text Input -->
              @if (field.type === 'text') {
                <input
                  type="text"
                  [id]="field.name"
                  [formControlName]="field.name"
                  [placeholder]="field.placeholder || ''"
                  class="w-full px-3 py-2 border border-secondary-300 dark:border-secondary-600 rounded-lg
                         bg-white dark:bg-secondary-800 text-secondary-900 dark:text-secondary-100
                         focus:ring-2 focus:ring-primary-500 focus:border-primary-500
                         placeholder-secondary-400 dark:placeholder-secondary-500
                         transition-colors duration-200"
                  [class.border-red-500]="isFieldInvalid(field.name)"
                />
              }

              <!-- Email Input -->
              @if (field.type === 'email') {
                <input
                  type="email"
                  [id]="field.name"
                  [formControlName]="field.name"
                  [placeholder]="field.placeholder || 'email@example.com'"
                  class="w-full px-3 py-2 border border-secondary-300 dark:border-secondary-600 rounded-lg
                         bg-white dark:bg-secondary-800 text-secondary-900 dark:text-secondary-100
                         focus:ring-2 focus:ring-primary-500 focus:border-primary-500
                         placeholder-secondary-400 dark:placeholder-secondary-500
                         transition-colors duration-200"
                  [class.border-red-500]="isFieldInvalid(field.name)"
                />
              }

              <!-- Number Input -->
              @if (field.type === 'number') {
                <input
                  type="number"
                  [id]="field.name"
                  [formControlName]="field.name"
                  [placeholder]="field.placeholder || '0'"
                  class="w-full px-3 py-2 border border-secondary-300 dark:border-secondary-600 rounded-lg
                         bg-white dark:bg-secondary-800 text-secondary-900 dark:text-secondary-100
                         focus:ring-2 focus:ring-primary-500 focus:border-primary-500
                         placeholder-secondary-400 dark:placeholder-secondary-500
                         transition-colors duration-200"
                  [class.border-red-500]="isFieldInvalid(field.name)"
                />
              }

              <!-- Select Input -->
              @if (field.type === 'select') {
                <select
                  [id]="field.name"
                  [formControlName]="field.name"
                  class="w-full px-3 py-2 border border-secondary-300 dark:border-secondary-600 rounded-lg
                         bg-white dark:bg-secondary-800 text-secondary-900 dark:text-secondary-100
                         focus:ring-2 focus:ring-primary-500 focus:border-primary-500
                         transition-colors duration-200"
                  [class.border-red-500]="isFieldInvalid(field.name)"
                >
                  <option value="" disabled>
                    {{ field.placeholder || 'Select an option' }}
                  </option>
                  @for (option of field.options; track option.value) {
                    <option [value]="option.value">{{ option.label }}</option>
                  }
                </select>
              }

              <!-- Textarea -->
              @if (field.type === 'textarea') {
                <textarea
                  [id]="field.name"
                  [formControlName]="field.name"
                  [placeholder]="field.placeholder || ''"
                  rows="4"
                  class="w-full px-3 py-2 border border-secondary-300 dark:border-secondary-600 rounded-lg
                         bg-white dark:bg-secondary-800 text-secondary-900 dark:text-secondary-100
                         focus:ring-2 focus:ring-primary-500 focus:border-primary-500
                         placeholder-secondary-400 dark:placeholder-secondary-500
                         resize-y min-h-[100px] transition-colors duration-200"
                  [class.border-red-500]="isFieldInvalid(field.name)"
                ></textarea>
              }

              <!-- Error Message -->
              @if (isFieldInvalid(field.name)) {
                <p class="mt-1 text-sm text-red-500">
                  @if (form.get(field.name)?.errors?.['required']) {
                    {{ field.label }} is required
                  } @else if (form.get(field.name)?.errors?.['email']) {
                    Please enter a valid email address
                  } @else {
                    Invalid input
                  }
                </p>
              }
            </div>
          }

          <!-- Submit Button -->
          <div class="pt-4">
            <button
              type="submit"
              [disabled]="form.invalid || isSubmitting"
              class="w-full sm:w-auto px-6 py-2.5 bg-primary-600 hover:bg-primary-700
                     text-white font-medium rounded-lg
                     focus:ring-4 focus:ring-primary-300 dark:focus:ring-primary-800
                     disabled:opacity-50 disabled:cursor-not-allowed
                     transition-colors duration-200 flex items-center justify-center gap-2"
            >
              @if (isSubmitting) {
                <svg class="animate-spin h-4 w-4" fill="none" viewBox="0 0 24 24">
                  <circle class="opacity-25" cx="12" cy="12" r="10" stroke="currentColor" stroke-width="4"></circle>
                  <path class="opacity-75" fill="currentColor" d="M4 12a8 8 0 018-8V0C5.373 0 0 5.373 0 12h4zm2 5.291A7.962 7.962 0 014 12H0c0 3.042 1.135 5.824 3 7.938l3-2.647z"></path>
                </svg>
                <span>Submitting...</span>
              } @else {
                <svg class="w-4 h-4" fill="none" stroke="currentColor" viewBox="0 0 24 24">
                  <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2"
                        d="M12 19l9 2-9-18-9 18 9-2zm0 0v-8" />
                </svg>
                <span>{{ formData.submitLabel || 'Submit' }}</span>
              }
            </button>
          </div>
        </form>
      </div>
    }
  `,
  styles: [`
    :host {
      display: block;
    }

    .gen-form {
      @apply animate-fade-in;
    }

    /* Ensure select arrow is visible in dark mode */
    select {
      background-image: url("data:image/svg+xml,%3csvg xmlns='http://www.w3.org/2000/svg' fill='none' viewBox='0 0 20 20'%3e%3cpath stroke='%236b7280' stroke-linecap='round' stroke-linejoin='round' stroke-width='1.5' d='M6 8l4 4 4-4'/%3e%3c/svg%3e");
      background-position: right 0.5rem center;
      background-repeat: no-repeat;
      background-size: 1.5em 1.5em;
      padding-right: 2.5rem;
      appearance: none;
    }
  `]
})
export class GenFormComponent implements OnInit, OnChanges {
  private readonly fb = inject(FormBuilder);

  data = input<FormData | null>(null);
  formSubmit = output<Record<string, unknown>>();
  actionClick = output<UIAction>();

  form: FormGroup = this.fb.group({});
  isSubmitting = false;

  ngOnInit(): void {
    this.buildForm();
  }

  ngOnChanges(): void {
    this.buildForm();
  }

  /**
   * Dynamically build the form based on field definitions
   */
  private buildForm(): void {
    const formData = this.data();
    if (!formData?.fields) return;

    const controls: Record<string, unknown[]> = {};

    for (const field of formData.fields) {
      const validators = [];

      if (field.required) {
        validators.push(Validators.required);
      }

      if (field.type === 'email') {
        validators.push(Validators.email);
      }

      controls[field.name] = ['', validators];
    }

    this.form = this.fb.group(controls);
  }

  /**
   * Check if a field is invalid and has been touched
   */
  isFieldInvalid(fieldName: string): boolean {
    const control = this.form.get(fieldName);
    return !!(control && control.invalid && (control.dirty || control.touched));
  }

  /**
   * Handle form submission
   */
  onSubmit(): void {
    if (this.form.invalid) {
      // Mark all fields as touched to show errors
      Object.keys(this.form.controls).forEach(key => {
        this.form.get(key)?.markAsTouched();
      });
      return;
    }

    this.isSubmitting = true;

    // Emit the form values
    const formValues = this.form.value;
    this.formSubmit.emit(formValues);

    // Create a function action for the form submission
    const submitAction: UIAction = {
      label: 'Form Submit',
      actionType: 'function',
      value: JSON.stringify(formValues)
    };
    this.actionClick.emit(submitAction);

    // Reset submitting state after a short delay
    setTimeout(() => {
      this.isSubmitting = false;
    }, 1000);
  }
}
