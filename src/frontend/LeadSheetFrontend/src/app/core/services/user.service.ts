import { Injectable } from '@angular/core';
import { Observable, throwError } from 'rxjs';
import { catchError, map, switchMap, tap } from 'rxjs/operators';
import { HttpClient } from '@angular/common/http';
import { UpdateUserProfileCommand, UserApiClient, UserProfileDto } from '../../api/user-client';
import { AuthService } from './auth.service';
import { AuthUser } from '../models/auth.models';
import { environment } from '../../../environments/environment';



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
          // Update the auth service with the resolved profile picture URL
          if (response.profilePictureUrl) {
            this.updateAuthUser({ profilePictureUrl: response.profilePictureUrl });
          }
        }),
        catchError((error) => {
          console.error('Error fetching user profile:', error);
          return throwError(() => new Error('Failed to fetch user profile. Please try again.'));
        })
      );
  }

  /**
   * Loads and updates the current auth user with the latest profile data including resolved avatar URL.
   * This is useful to call after login to ensure the auth user has the complete profile information.
   * @returns Observable<void> indicating completion.
   */
  refreshAuthUserProfile(): Observable<void> {
    return this.getUserProfile().pipe(
      map((profile) => {
        // The getUserProfile() method already updates the auth user via tap()
        console.log('Auth user profile refreshed with avatar URL:', profile.profilePictureUrl);
      }),
      catchError((error) => {
        console.warn('Failed to refresh auth user profile:', error);
        // Don't fail completely, just log the warning
        return [];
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
      profilePictureObjectKey: dto.profilePictureObjectKey,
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
   * Uploads a profile picture using the FileStorageService via API Gateway.
   * This follows the LeadSheet E-commerce microservices pattern.
   * @param file The image file to upload.
   * @returns Observable<{fileId: string, downloadUrl: string, objectKey: string}> with the uploaded image details.
   */
  uploadProfilePicture(file: File): Observable<{fileId: string, downloadUrl: string, objectKey: string}> {
    const user = this.authService.currentUser();
    if (!user?.id) {
      return throwError(() => new Error('No authenticated user found.'));
    }

    const formData = new FormData();
    formData.append('file', file);
    formData.append('userId', user.id);
    formData.append('purpose', 'avatar');
    formData.append('entityType', 'user');
    formData.append('entityId', user.id);

    return this.http.post<any>(`${environment.apiUrl}/api/files/upload`, formData).pipe(
      map((response) => {
        if (!response.isSuccess) {
          throw new Error(response.message || 'Upload failed');
        }
        return {
          fileId: response.data.fileId,
          downloadUrl: response.data.url || response.data.downloadUrl, // Use url first, fallback to downloadUrl
          objectKey: response.data.objectKey // FileStorageService should return the object key
        };
      }),
      catchError((error) => {
        console.error('Error uploading profile picture:', error);
        const errorMsg = error.error?.message || error.message || 'Failed to upload profile picture. Please try again.';
        return throwError(() => new Error(errorMsg));
      })
    );
  }

  /**
   * Uploads a profile picture and updates the user profile with the new image.
   * This is a convenience method that combines upload + profile update.
   * @param file The image file to upload.
   * @returns Observable<string> with the uploaded image URL.
   */
  uploadAndUpdateProfilePicture(file: File): Observable<string> {
    return this.uploadProfilePicture(file).pipe(
      tap((uploadResult) => {
        console.log('Upload completed, downloadUrl:', uploadResult.downloadUrl);
        console.log('Object key:', uploadResult.objectKey);
        // Immediately update auth state with the new profile picture
        const updateData: Partial<UserProfileDto> = {
          profilePictureUrl: uploadResult.downloadUrl,
          profilePictureObjectKey: uploadResult.objectKey
        };
        this.updateAuthUser(updateData);
      }),
      switchMap((uploadResult) => {
        // Update user profile with the new profile picture - use object key for persistence
        const updateData: Partial<UserProfileDto> = {
          profilePictureObjectKey: uploadResult.objectKey,
          // Don't update profilePictureUrl as it will be resolved by the backend
          profilePictureUrl: undefined
        };
        
        return this.updateUserProfile(updateData).pipe(
          map(() => uploadResult.downloadUrl)
        );
      }),
      catchError((error) => {
        console.error('Error uploading and updating profile picture:', error);
        return throwError(() => new Error('Failed to upload and update profile picture. Please try again.'));
      })
    );
  }

  /**
   * Updates the AuthService's currentUser with new profile data.
   * @param dto Partial<UserProfileDto> with updated fields.
   */
  private updateAuthUser(dto: Partial<UserProfileDto>): void {
    const current = this.authService.currentUser();
    console.log('updateAuthUser called with:', dto);
    console.log('Current user before update:', current);
    
    if (current) {
      const updatedUser: AuthUser = {
        ...current,
        userName: dto.userName || current.userName,
        firstName: dto.firstName || current.firstName,
        lastName: dto.lastName || current.lastName,
        email: dto.email || current.email,
        profilePictureUrl: dto.profilePictureUrl || current.profilePictureUrl,
        fullName: `${dto.firstName || current.firstName} ${dto.lastName || current.lastName}`,
      };
      
      console.log('Updated user object:', updatedUser);
      console.log('New profilePictureUrl:', updatedUser.profilePictureUrl);
      
      this.authService.updateAuthState({
        user: updatedUser,
        isAuthenticated: true,
        token: this.authService.getToken(),
      });
      this.authService.storeUser(updatedUser);
    }
  }
}
