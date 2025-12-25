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
      return;
    }

    this.loading = true;

    // Extract parameters BEFORE calling the service
    this.route.queryParams.subscribe((params) => {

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
            this.router.navigate(['/auth/login'], {
              queryParams: { error: this.error },
            });
            return of(null);
          })
        )
        .subscribe({
          next: (result) => {
            if (result) {
              // Navigation is already handled by AuthService via AuthFlowService
              // No need to navigate here - it would override the correct navigation
            } else {
            }
            this.loading = false;
          },
          complete: () => {
            this.loading = false;
          },
        });
    });
  }
}
