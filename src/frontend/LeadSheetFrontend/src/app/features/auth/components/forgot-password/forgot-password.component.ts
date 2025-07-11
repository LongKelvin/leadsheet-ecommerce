import { Component } from '@angular/core';
import { ReactiveFormsModule, FormBuilder, FormGroup, Validators } from '@angular/forms';
import { Router } from '@angular/router';
// Removed MatFormFieldModule, MatInputModule, MatButtonModule as they are no longer directly used in HTML
import { AuthService } from '../../../../core/services/auth.service';
import { NotificationService } from '../../../../core/services/notification.service';
import { CommonModule } from '@angular/common'; // Keep CommonModule for *ngIf

@Component({
  selector: 'app-forgot-password',
  standalone: true,
  imports: [
    CommonModule,
    ReactiveFormsModule,
    // Removed MatFormFieldModule, MatInputModule, MatButtonModule
  ],
  templateUrl: './forgot-password.component.html',
  styleUrl: './forgot-password.component.css'
})
export class ForgotPasswordComponent {
  forgotPasswordForm: FormGroup;
  isLoading = false;
  showSuccessMessage = false; // New property to control success message visibility

  constructor(
    private fb: FormBuilder,
    private authService: AuthService,
    private notificationService: NotificationService, // Still useful for error notifications
    private router: Router
  ) {
    this.forgotPasswordForm = this.fb.group({
      email: ['', [Validators.required, Validators.email]]
    });
  }

  onSubmit(): void {
    if (this.forgotPasswordForm.invalid) {
      // Optionally, you can still show a notification for invalid form
      this.notificationService.showError('Please enter a valid email address.');
      return;
    }

    this.isLoading = true;
    const email = this.forgotPasswordForm.value.email;

    this.authService.requestPasswordReset(email).subscribe({
      next: () => {
        this.isLoading = false;
        this.showSuccessMessage = true; // Set to true to display the success message HTML
        // Removed this.notificationService.showSuccess() and this.router.navigate()
        // as the success message is now handled directly in the HTML.
      },
      error: (error) => {
        this.isLoading = false;
        this.notificationService.showError(error.message || 'An error occurred. Please try again.');
      }
    });
  }

  navigate(path: string) {
    console.log('Navigating to:', path);
    this.router
      .navigate([path])
      .catch((err) => console.error('Navigation error:', err));
  }
}
