import { Component, OnInit } from '@angular/core';
import { ActivatedRoute, Router } from '@angular/router';
import { CommonModule } from '@angular/common';
import { AuthService } from '../../../../core/services/auth.service';

@Component({
  selector: 'app-confirm-email',
  standalone: true,
  imports: [CommonModule],
  templateUrl: './confirm-email.component.html',
  styleUrl: './confirm-email.component.css'
})
export class ConfirmEmailComponent implements OnInit {
  userId: string | null = null;
  token: string | null = null;
  isLoading = true;
  isSuccess = false;
  errorMessage: string | null = null;

  constructor(
    private route: ActivatedRoute,
    private router: Router,
    private authService: AuthService
  ) {}

  ngOnInit(): void {
    this.route.queryParams.subscribe(params => {
      this.userId = params['userId'];
      this.token = params['token'];

      if (!this.userId || !this.token) {
        this.errorMessage = 'Invalid confirmation link. Please check your email or request a new confirmation email.';
        this.isLoading = false;
        return;
      }

      this.confirmEmail();
    });
  }

  confirmEmail(): void {
    if (!this.userId || !this.token) {
      return;
    }

    this.authService.confirmEmail(this.userId, this.token).subscribe({
      next: (response) => {
        this.isLoading = false;
        this.isSuccess = true;
      },
      error: (error) => {
        this.isLoading = false;
        this.errorMessage = error.message || 'Email confirmation failed. Please try again or contact support.';
      }
    });
  }

  navigateToLogin(): void {
    this.router.navigate(['/auth/login']);
  }

  resendConfirmation(): void {
    // TODO: Implement resend confirmation email functionality
    // This would require a new API endpoint in the backend
  }
}