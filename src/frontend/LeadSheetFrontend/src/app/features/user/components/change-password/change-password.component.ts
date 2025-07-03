import { Component, OnInit } from '@angular/core';
import { FormBuilder, FormGroup, Validators, ReactiveFormsModule } from '@angular/forms';
import { CommonModule } from '@angular/common';
import { Router, RouterModule } from '@angular/router';
import { AuthService } from '../../../../core/services/auth.service';


@Component({
  selector: 'app-change-password',
  standalone: true,
  imports: [CommonModule, ReactiveFormsModule, RouterModule],
  templateUrl: './change-password.component.html',
  styleUrl: './change-password.component.css'
})
export class ChangePasswordComponent implements OnInit {
  changePasswordForm: FormGroup;
  isLoading = false;
  isSuccess = false;
  errorMessage: string | null = null;
  userId: string | null = null;

  constructor(
    private fb: FormBuilder,
    private router: Router,
    private authService: AuthService
  ) {
    this.changePasswordForm = this.fb.group({
      currentPassword: ['', [Validators.required]],
      newPassword: ['', [Validators.required, Validators.minLength(6)]],
      confirmNewPassword: ['', [Validators.required]]
    }, { validators: this.passwordMatchValidator });
  }

  ngOnInit(): void {
    // Get userId from authentication service or token
    this.userId = this.authService.getCurrentUserId();

    if (!this.userId) {
      // Redirect to login if no authenticated user
      this.router.navigate(['/auth/login']);
    }
  }

  passwordMatchValidator(form: FormGroup) {
    const newPassword = form.get('newPassword');
    const confirmNewPassword = form.get('confirmNewPassword');

    if (newPassword && confirmNewPassword && newPassword.value !== confirmNewPassword.value) {
      return { passwordMismatch: true };
    }
    return null;
  }

  onSubmit(): void {
    if (this.changePasswordForm.valid && this.userId) {
      this.isLoading = true;
      this.errorMessage = null;

      const changePasswordData = {
        userId: this.userId,
        currentPassword: this.changePasswordForm.get('currentPassword')?.value,
        newPassword: this.changePasswordForm.get('newPassword')?.value,
        confirmNewPassword: this.changePasswordForm.get('confirmNewPassword')?.value
      };

      this.authService.changePassword(changePasswordData).subscribe({
        next: (response) => {
          this.isLoading = false;
          this.isSuccess = true;
          this.changePasswordForm.reset();

          // Show success message for 5 seconds, then redirect or stay on page
          setTimeout(() => {
            this.isSuccess = false;
            // Optionally redirect to profile or dashboard
            // this.router.navigate(['/profile']);
          }, 5000);
        },
        error: (error) => {
          this.isLoading = false;
          this.errorMessage = error.error?.message || 'Failed to change password. Please try again.';
        }
      });
    }
  }

  onCancel(): void {
    // Navigate back to profile or dashboard
    this.router.navigate(['/profile']); // Adjust route as needed
  }

  // Getter methods for form validation
  get currentPassword() { return this.changePasswordForm.get('currentPassword'); }
  get newPassword() { return this.changePasswordForm.get('newPassword'); }
  get confirmNewPassword() { return this.changePasswordForm.get('confirmNewPassword'); }
}
