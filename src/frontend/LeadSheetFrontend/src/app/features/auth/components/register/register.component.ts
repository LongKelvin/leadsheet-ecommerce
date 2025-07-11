import { Component, OnInit } from '@angular/core';
import { ReactiveFormsModule, FormBuilder, FormGroup, Validators, ValidatorFn, AbstractControl, ValidationErrors } from '@angular/forms';
import { Router, RouterLink, RouterOutlet } from '@angular/router';
import { CommonModule } from '@angular/common';
import { AuthService } from '../../../../core/services/auth.service';
import { UserDto, UserType } from '../../../../api/auth-client';
import { RegistrationError } from '../../../../core/models/auth.models';


@Component({
  selector: 'app-register',
  standalone: true,
  imports: [CommonModule, ReactiveFormsModule],
  templateUrl: './register.component.html',
  styleUrls: ['./register.component.css']
})
export class RegisterComponent implements OnInit {

  registerForm!: FormGroup;
  errorMessage: string | null = null;
  specificErrors: string[] = [];
  isLoading: boolean = false;
  showSuccessPage: boolean = false;
  registeredUser: UserDto | null = null;
  countdown: number = 10;
  countdownInterval: any;

  constructor(
    private fb: FormBuilder,
    private router: Router,
    private authService: AuthService) {}

  ngOnInit(): void {
    console.log('Register component initialized');
    this.registerForm = this.fb.group({
      email: ['', [Validators.required, Validators.email]],
      username: ['', [Validators.required, Validators.minLength(3)]],
      password: ['', [Validators.required, Validators.minLength(6), this.passwordStrengthValidator]],
      confirmPassword: ['', [Validators.required]]
    }, { validators: this.passwordMatchValidator });

    // Subscribe to isLoading$ from AuthService to update local loading state
    this.authService.isLoading$.subscribe(loading => {
      this.isLoading = loading;
    });
  }

  ngOnDestroy(): void {
    if (this.countdownInterval) {
      clearInterval(this.countdownInterval);
    }
  }

  passwordStrengthValidator: ValidatorFn = (control: AbstractControl): ValidationErrors | null => {
    const password = control.value;
    if (!password) return null;

    const hasSpecialChar = /[!@#$%^&*(),.?":{}|<> ]/.test(password);
    const hasNumber = /\d/.test(password);
    const hasUpperCase = /[A-Z]/.test(password);
    const hasLowerCase = /[a-z]/.test(password);

    const errors: any = {};

    if (!hasSpecialChar) errors.noSpecialChar = true;
    if (!hasNumber) errors.noNumber = true;
    if (!hasUpperCase) errors.noUpperCase = true;
    if (!hasLowerCase) errors.noLowerCase = true;

    return Object.keys(errors).length ? errors : null;
  };

  passwordMatchValidator: ValidatorFn = (control: AbstractControl): ValidationErrors | null => {
    const password = control.get('password');
    const confirmPassword = control.get('confirmPassword');

    if (!password || !confirmPassword || !confirmPassword.value) {
      return null;
    }

    return password.value === confirmPassword.value ? null : { passwordMismatch: true };
  };

  private parseBackendErrors(error: RegistrationError): void {
    this.specificErrors = [];
    this.errorMessage = null;

    // Handle specific error messages from backend
    if (error.errors && error.errors.length > 0) {
      this.specificErrors = error.errors;

      // Set a general message based on specific errors
      if (this.specificErrors.some(err => err.toLowerCase().includes('email'))) {
        this.errorMessage = 'Email validation errors occurred';
      } else if (this.specificErrors.some(err => err.toLowerCase().includes('username'))) {
        this.errorMessage = 'Username validation errors occurred';
      } else if (this.specificErrors.some(err => err.toLowerCase().includes('password'))) {
        this.errorMessage = 'Password validation errors occurred';
      } else {
        this.errorMessage = 'Registration validation failed';
      }
    } else {
      // Fallback to general message
      this.errorMessage = error.message || 'Registration failed. Please try again.';

      // Try to parse common error scenarios from the message
      const message = error.message?.toLowerCase() || '';
      if (message.includes('email already exists') || message.includes('email is already taken')) {
        this.specificErrors = ['This email address is already registered. Please use a different email or try signing in.'];
      } else if (message.includes('username already exists') || message.includes('username is already taken')) {
        this.specificErrors = ['This username is already taken. Please choose a different username.'];
      } else if (message.includes('invalid email')) {
        this.specificErrors = ['Please provide a valid email address.'];
      } else if (message.includes('password')) {
        this.specificErrors = ['Password does not meet requirements. Please check password strength.'];
      }
    }
  }

  private startCountdown(): void {
    this.countdown = 15;
    this.countdownInterval = setInterval(() => {
      this.countdown--;
      if (this.countdown <= 0) {
        clearInterval(this.countdownInterval);
        this.navigateToLogin();
      }
    }, 1000);
  }

  private navigateToLogin(): void {
    this.router.navigate(['auth/login']);
  }

  register(): void {
    console.info('register button is invoking');

    this.errorMessage = null;
    this.specificErrors = [];

    if (this.registerForm.valid) {
      this.isLoading = true;

      console.log('Register form submitted:', this.registerForm.value);

      const { email, username, password, confirmPassword } = this.registerForm.value;

      this.authService
        .register({
          email: email,
          userName: username,
          password: password,
          confirmPassword: confirmPassword,
          firstName: 'test',
          lastName: 'test',
          userType: UserType.Member
        })
        .subscribe({
          next: (result: any) => {
            console.log('Register successful', result);

            // Handle successful registration
            if (result && result.success !== false) {
              this.registeredUser = result.user || result;
              this.showSuccessPage = true;
              this.startCountdown();
            } else {
              // Handle case where result indicates failure
              this.parseBackendErrors(result);
            }

            this.isLoading = false;
          },
          error: (error: RegistrationError) => {
            console.error('Register failed', error);
            this.parseBackendErrors(error);
            this.isLoading = false;
          },
          complete: () => {
            console.info("register request completed");
          },
        });
    } else {
      // Handle form validation errors
      Object.keys(this.registerForm.controls).forEach(key => {
        this.registerForm.get(key)?.markAsTouched();
      });

      if (this.registerForm.errors?.['passwordMismatch']) {
        this.errorMessage = 'Passwords do not match.';
      } else {
        this.errorMessage = 'Please complete all required fields correctly.';
      }
    }
  }

  getPasswordErrors(): string[] {
    const passwordControl = this.registerForm.get('password');
    if (!passwordControl?.errors || !passwordControl.touched) return [];

    const errors: string[] = [];
    if (passwordControl.errors['required']) errors.push('Password is required');
    if (passwordControl.errors['minlength']) errors.push('Password must be at least 6 characters');
    if (passwordControl.errors['noSpecialChar']) errors.push('Password must contain at least one special character');
    if (passwordControl.errors['noNumber']) errors.push('Password must contain at least one number');
    if (passwordControl.errors['noUpperCase']) errors.push('Password must contain at least one uppercase letter');
    if (passwordControl.errors['noLowerCase']) errors.push('Password must contain at least one lowercase letter');

    return errors;
  }

  navigate(path: string): void {
    console.log('Navigating to:', path);
    this.router.navigate([path]).catch(err => console.error('Navigation error:', err));
  }

  backToRegister(): void {
    this.showSuccessPage = false;
    this.registeredUser = null;
    if (this.countdownInterval) {
      clearInterval(this.countdownInterval);
    }
  }

  goToLogin(): void {
    if (this.countdownInterval) {
      clearInterval(this.countdownInterval);
    }
    this.navigateToLogin();
  }
}
