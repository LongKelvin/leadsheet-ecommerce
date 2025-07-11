import { Injectable } from '@angular/core';
import { Observable, throwError } from 'rxjs';
import { catchError, map, switchMap, tap } from 'rxjs/operators';
import { HttpClient } from '@angular/common/http';
import { UpdateUserProfileCommand, UserApiClient, UserProfileDto } from '../../api/user-client';
import { AuthService } from './auth.service';
import { AuthUser } from '../models/auth.models';



@Injectable({
  providedIn: 'root',
})
export class UserService {
  constructor(
    private userApiClient: UserApiClient,
    private authService: AuthService,
    private http: HttpClient
  ) {}

  /**
   * Fetches the user profile for the current authenticated user.
   * @returns Observable<UserProfileDto> with the user's profile data.
   */
  getUserProfile(): Observable<UserProfileDto> {
      const user = this.authService.currentUser();
      if (!user?.id) {
        return throwError(() => new Error('No authenticated user found.'));
      }

      return this.userApiClient.getUserProfile(user.id).pipe(
        tap((response) => {
          console.log('User profile response:', response);
        }),
        catchError((error) => {
          console.error('Error fetching user profile:', error);
          return throwError(() => new Error('Failed to fetch user profile. Please try again.'));
        })
      );
  }


  /**
   * Updates the user profile with the provided data.
   * @param dto Partial<UserProfileDto> containing fields to update.
   * @returns Observable<void> indicating success or failure.
   */
  updateUserProfile(dto: Partial<UserProfileDto>): Observable<void> {
    const user = this.authService.currentUser();
    if (!user?.id) {
      return throwError(() => new Error('No authenticated user found.'));
    }

    const command = new UpdateUserProfileCommand({
      userId: user.id,
      firstName: dto.firstName,
      lastName: dto.lastName,
      phoneNumber: dto.phoneNumber,
      dateOfBirth: dto.dateOfBirth,
      profilePictureUrl: dto.profilePictureUrl,
      bio: dto.bio,
      companyName: dto.companyName,
      musicalGenres: dto.musicalGenres,
      instruments: dto.instruments,
      website: dto.website,
    });

    return this.userApiClient.updateUserProfile(user.id, command).pipe(
      map((result) => {
        if (!result.succeeded) {
          throw new Error(result.message || 'Failed to update profile.');
        }
        // Update AuthService's currentUser with new data
        this.updateAuthUser(dto);
      }),
      catchError((error) => {
        console.error('Error updating user profile:', error);
        return throwError(() => new Error(error.message || 'Failed to update profile. Please try again.'));
      })
    );
  }

  /**
   * Uploads a profile picture and returns the URL.
   * @param file The image file to upload.
   * @returns Observable<string> with the uploaded image URL.
   */
  uploadProfilePicture(file: File): Observable<string> {
    const formData = new FormData();
    formData.append('file', file);

    return this.http.post<{ url: string }>('/api/user/upload-profile-picture', formData).pipe(
      map((response) => response.url),
      catchError((error) => {
        console.error('Error uploading profile picture:', error);
        return throwError(() => new Error('Failed to upload profile picture. Please try again.'));
      })
    );
  }

  /**
   * Updates the AuthService's currentUser with new profile data.
   * @param dto Partial<UserProfileDto> with updated fields.
   */
  private updateAuthUser(dto: Partial<UserProfileDto>): void {
    const current = this.authService.currentUser();
    if (current) {
      const updatedUser: AuthUser = {
        ...current,
        userName: dto.userName || current.userName,
        firstName: dto.firstName || current.firstName,
        lastName: dto.lastName || current.lastName,
        email: dto.email || current.email,

        fullName: `${dto.firstName || current.firstName} ${dto.lastName || current.lastName}`,
      };
      this.authService.updateAuthState({
        user: updatedUser,
        isAuthenticated: true,
        token: this.authService.getToken(),
      });
      this.authService.storeUser(updatedUser);
    }
  }
}
