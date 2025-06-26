import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable, throwError } from 'rxjs';
import { catchError, map } from 'rxjs/operators';
import { AuthApiClient } from '../../api/auth-client';


@Injectable({
  providedIn: 'root'
})
export class AuthService {
  private authClient: AuthApiClient;

  constructor(private http: HttpClient) {
    this.authClient = new AuthApiClient(http, 'https://localhost:5001');
  }

  register(email: string, username: string, password: string): Observable<any> {
    return this.authClient.register({ email, username, password }).pipe(
      catchError(err => {
        console.error('Registration error:', err);
        return throwError(() => new Error('Registration failed'));
      })
    );
  }

  login(email: string, password: string): Observable<string> {
    return this.authClient.login({ email, password }).pipe(
      map(response => response.token),
      catchError(err => {
        console.error('Login error:', err);
        return throwError(() => new Error('Login failed'));
      })
    );
  }
}
