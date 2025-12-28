import { Component, inject, OnInit } from '@angular/core';
import {
  ReactiveFormsModule,
  FormBuilder,
  FormGroup,
  Validators,
} from '@angular/forms';
import { Router, ActivatedRoute } from '@angular/router';
import { CommonModule } from '@angular/common';
import { AuthService } from '../../../../core/services/auth.service';
import { AuthFlowService } from '../../../../core/services/auth-flow.service';

@Component({
  selector: 'app-login',
  standalone: true,
  imports: [CommonModule, ReactiveFormsModule],
  templateUrl: './login.component.html',
  styleUrls: ['./login.component.css'],
})
export class LoginComponent implements OnInit {
  loginForm: FormGroup;
  isLoading = false;
  errorMessage = '';
  infoMessage = '';
  returnUrl = '/home';
  reason: 'existing_account' | 'auth_required' | 'session_expired' | null = null;

  private readonly fb: FormBuilder = inject(FormBuilder);
  private readonly router: Router = inject(Router);
  private readonly route: ActivatedRoute = inject(ActivatedRoute);
  private readonly authService: AuthService = inject(AuthService);
  private readonly authFlowService: AuthFlowService = inject(AuthFlowService);

  constructor() {
    this.loginForm = this.fb.group({
      email: ['', [Validators.required, Validators.email]],
      password: ['', [Validators.required, Validators.minLength(6)]],
    });
  }

  ngOnInit(): void {
    // Read query parameters for redirect context
    this.route.queryParams.subscribe(params => {
      this.returnUrl = params['returnUrl'] || '/home';
      this.reason = params['reason'] as 'existing_account' | 'auth_required' | 'session_expired';
      
      // Display reason-based message
      if (this.reason) {
        this.infoMessage = this.authFlowService.getMessageForReason(
          this.reason,
          params['email']
        );
      }
      
      // Pre-fill email if provided
      if (params['email']) {
        this.loginForm.patchValue({ email: params['email'] });
      }
    });
  }

  login(): void {
    if (this.loginForm.valid) {
      this.isLoading = true;
      this.errorMessage = '';

      this.authService
        .login({
          emailOrUserName: this.loginForm.value.email,
          password: this.loginForm.value.password,
        })
        .subscribe({
          next: (result) => {
            // Use AuthFlowService to handle post-login flow
            const navigateToUrl = this.authFlowService.handlePostLogin();
            
            // Navigate to the target URL
            this.router.navigateByUrl(navigateToUrl).then(
              (success) => {
                if (!success) {
                  console.warn('Navigation to', navigateToUrl, 'failed, falling back to /home');
                  this.router.navigate(['/home']);
                }
              },
              (error) => {
                console.error('Navigation error:', error);
                this.router.navigate(['/home']);
              }
            );
          },
          error: (error) => {
            this.errorMessage = error.message || 'Login failed. Please check your credentials and try again.';
            this.isLoading = false;
          },
          complete: () => {
            this.isLoading = false;
          },
        });
    } else {
      Object.keys(this.loginForm.controls).forEach((key) => {
        this.loginForm.get(key)?.markAsTouched();
      });
      this.errorMessage = 'Please fill in all required fields correctly.';
    }
  }

  loginWithGoogle(): void {
    this.isLoading = true;
    this.errorMessage = '';
    // Use returnUrl from query params, not hardcoded '/home'
    this.authService.loginWithGoogle(this.returnUrl);
  }

  navigate(path: string): void {
    this.router
      .navigate([path])
      .catch((err) => console.error('Navigation error:', err));
  }
}
