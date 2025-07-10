import { Component, inject } from '@angular/core';
import {
  ReactiveFormsModule,
  FormBuilder,
  FormGroup,
  Validators,
} from '@angular/forms';
import { Router } from '@angular/router';
import { CommonModule } from '@angular/common';
import { AuthService } from '../../../../core/services/auth.service';

@Component({
  selector: 'app-login',
  standalone: true,
  imports: [CommonModule, ReactiveFormsModule],
  templateUrl: './login.component.html',
  styleUrls: ['./login.component.css'],
})
export class LoginComponent {
  loginForm: FormGroup;
  isLoading = false;
  errorMessage = '';

  private readonly fb: FormBuilder = inject(FormBuilder);
  private readonly router: Router = inject(Router);
  private readonly authService: AuthService = inject(AuthService);

  constructor() {
    this.loginForm = this.fb.group({
      email: ['', [Validators.required, Validators.email]],
      password: ['', [Validators.required, Validators.minLength(6)]],
    });
  }

  login(): void {
    console.info('Login button is invoking');

    if (this.loginForm.valid) {
      this.isLoading = true;
      this.errorMessage = '';

      console.log('Login form submitted:', this.loginForm.value);

      this.authService
        .login({
          emailOrUserName: this.loginForm.value.email,
          password: this.loginForm.value.password,
        })
        .subscribe({
          next: (result) => {
            console.log('Login successful', result);
            this.router.navigate(['/home']);
          },
          error: (error) => {
            console.error('Login failed', error);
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
    console.info('Google login button is invoking');
    this.isLoading = true;
    this.errorMessage = '';
    this.authService.loginWithGoogle('/home');
  }

  navigate(path: string): void {
    console.log('Navigating to:', path);
    this.router
      .navigate([path])
      .catch((err) => console.error('Navigation error:', err));
  }
}
