import { Component, OnInit } from '@angular/core';
import { ReactiveFormsModule, FormBuilder, FormGroup, Validators } from '@angular/forms';
import { Router, ActivatedRoute } from '@angular/router';
import { CommonModule } from '@angular/common';
import { AuthService } from '../../../../core/services/auth.service';

@Component({
  selector: 'app-login',
  standalone: true,
  imports: [CommonModule, ReactiveFormsModule],
  templateUrl: './login.component.html',
  styleUrls: ['./login.component.css']
})
export class LoginComponent implements OnInit {
  loginForm: FormGroup;
  isLoading = false;
  errorMessage = '';

  constructor(
    private fb: FormBuilder,
    private router: Router,
    private route: ActivatedRoute,
    private authService: AuthService
  ) {
    this.loginForm = this.fb.group({
      email: ['', [Validators.required, Validators.email]],
      password: ['', [Validators.required, Validators.minLength(6)]]
    });
  }

  ngOnInit(): void {
    // Check for Google callback parameters
    this.route.queryParams.subscribe(params => {
      if (params['code'] || params['error']) {
        this.handleGoogleCallback();
      }
    });
  }

  login(): void {
    console.info('login button is invoking');

    if (this.loginForm.valid) {
      this.isLoading = true;
      this.errorMessage = '';

      console.log('Login form submitted:', this.loginForm.value);

      this.authService
        .login({
          emailOrUserName: this.loginForm.value.email,
          password: this.loginForm.value.password
        })
        .subscribe({
          next: (result) => {
            console.log('Login successful', result);
            this.router.navigate(['/home']);
          },
          error: (error) => {
            console.error('Login failed', error);
            this.errorMessage = 'Login failed. Please try again.';
            this.isLoading = false;
          },
          complete: () => {
            this.isLoading = false;
          }
        });
    } else {
      Object.keys(this.loginForm.controls).forEach((key) => {
        this.loginForm.get(key)?.markAsTouched();
      });
    }
  }

  loginWithGoogle(): void {
    console.info('Google login button is invoking');
    this.isLoading = true;
    this.errorMessage = '';
    this.authService.loginWithGoogle('/home');
  }

  private handleGoogleCallback(): void {
    this.isLoading = true;
    this.authService.handleGoogleCallback().subscribe({
      next: (result) => {
        console.log('Google login successful', result);
        this.router.navigate(['/home']);
      },
      error: (error) => {
        console.error('Google login failed', error);
        this.errorMessage = 'Google login failed. Please try again.';
        this.isLoading = false;
      },
      complete: () => {
        this.isLoading = false;
      }
    });
  }

  navigate(path: string): void {
    console.log('Navigating to:', path);
    this.router
      .navigate([path])
      .catch((err) => console.error('Navigation error:', err));
  }
}
