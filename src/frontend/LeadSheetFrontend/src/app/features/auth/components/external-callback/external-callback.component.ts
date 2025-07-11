import { Component, inject, OnInit, PLATFORM_ID } from '@angular/core';
import { Router, ActivatedRoute } from '@angular/router';
import { AuthService } from '../../../../core/services/auth.service';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { CommonModule, isPlatformBrowser } from '@angular/common';
import { catchError, of } from 'rxjs';

@Component({
  selector: 'app-callback',
  standalone: true,
  imports: [CommonModule, MatProgressSpinnerModule],
  templateUrl: './external-callback.component.html',
  styleUrls: ['./external-callback.component.css'],
})
export class CallbackComponent implements OnInit {
  error: string | null = null;
  loading = false;

  private readonly authService: AuthService = inject(AuthService);
  router: Router = inject(Router);
  private readonly route: ActivatedRoute = inject(ActivatedRoute);
  private readonly platformId: Object = inject(PLATFORM_ID);

  ngOnInit(): void {
    if (!isPlatformBrowser(this.platformId)) {
      console.warn(
        'Callback skipped: running in SSR. Waiting for client-side rendering.'
      );
      return;
    }

    console.log(
      'CallbackComponent running in browser, processing /auth/callback'
    );
    this.loading = true;

    // Extract parameters BEFORE calling the service
    this.route.queryParams.subscribe((params) => {
      console.log('Callback query params:', params);

      const code = params['code'];
      const state = params['state'];
      const error = params['error'];

      // Pass parameters to a modified auth service method
      this.authService
        .handleGoogleCallbackWithParams(code, state, error)
        .pipe(
          catchError((err) => {
            this.error =
              err.message || 'Google login failed. Please try again.';
            console.error('Callback error:', err);
            this.router.navigate(['/auth/login'], {
              queryParams: { error: this.error },
            });
            return of(null);
          })
        )
        .subscribe({
          next: (result) => {
            if (result) {
              console.log('Google callback successful:', result.message);
              this.router.navigate(['/home']);
            } else {
              console.warn('No result from handleGoogleCallback');
            }
            this.loading = false;
          },
          complete: () => {
            console.log('Callback processing complete');
            this.loading = false;
          },
        });
    });
  }
}
