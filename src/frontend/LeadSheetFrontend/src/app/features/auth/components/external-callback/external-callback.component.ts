import { Component, inject, Inject, OnInit, PLATFORM_ID } from '@angular/core';
import { Router } from '@angular/router';
import { AuthService } from '../../../../core/services/auth.service';
import { MatProgressSpinnerModule} from '@angular/material/progress-spinner';
import { CommonModule, isPlatformBrowser } from '@angular/common';
import { catchError, of } from 'rxjs';
@Component({
  selector: 'app-callback',
  standalone: true,
  imports: [CommonModule, MatProgressSpinnerModule],
  templateUrl: './external-callback.component.html',
  styleUrls: ['./external-callback.component.css']
})

export class CallbackComponent implements OnInit {
  private authService: AuthService = inject(AuthService);
  private router: Router = inject(Router);
  private platformId: Object = inject(PLATFORM_ID);
  error: string | null = null;

  ngOnInit(): void {
    if (!isPlatformBrowser(this.platformId)) {
      console.warn('Callback skipped: running in SSR');
      return;
    }

    this.authService.handleGoogleCallback().pipe(
      catchError((err) => {
        this.error = err.message || 'Google login failed. Please try again.';
        console.error('Callback error:', err);
        this.router.navigate(['/auth/login'], { queryParams: { error: this.error } });
        return of(null);
      })
    ).subscribe({
      next: (result) => {
        if (result) {
          console.log('Google callback successful:', result.message);
        }
      }
    });
  }
}
