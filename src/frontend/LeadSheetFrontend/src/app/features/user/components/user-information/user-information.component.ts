import { CommonModule } from '@angular/common';
import { Component, OnInit } from '@angular/core';
import { ReactiveFormsModule, FormBuilder, FormGroup, Validators } from '@angular/forms';
import { Router } from '@angular/router';
import { Signal } from '@angular/core';
import { AuthUser } from '../../../../core/models/auth.models';
import { UserService } from '../../../../core/services/user.service';
import { AuthService } from '../../../../core/services/auth.service';
import { UserProfileDto } from '../../../../api/user-client';
import { generateUserAvatarTextByUserName } from '../../../../shared/utils/user.utils';

@Component({
  selector: 'app-user-information',
  standalone: true,
  templateUrl: './user-information.component.html',
  styleUrls: ['./user-information.component.css'],
  imports: [CommonModule, ReactiveFormsModule],
})
export class UserInformationComponent implements OnInit {
  user: Signal<AuthUser | null>;
  profileForm: FormGroup;

  // Profile picture preview URL - this will contain either:
  // 1. A resolved URL from FileStorageService (for uploaded files)
  // 2. null or empty string (when no profile picture is set)
  // The backend now returns resolved URLs via FileUrlResolver service
  profilePicturePreview: string | null = null;

  errorMessage: string | null = null;
  successMessage: string | null = null;
  isSubmitting = false;

  // Text to display in generated avatar when no profile picture is available
  userTextAvatar: string = "N/A"

  constructor(
    private fb: FormBuilder,
    private userService: UserService,
    private authService: AuthService,
    private router: Router
  ) {
    this.user = this.authService.currentUser;
    this.profileForm = this.fb.group({
      userName: ['', [Validators.required, Validators.minLength(3)]],
      firstName: ['', Validators.required],
      lastName: ['', Validators.required],
      email: ['', [Validators.required, Validators.email]],
      phoneNumber: [''],
      bio: [''],
      companyName: [''],
      dateOfBirth: [''],
      musicalGenres: [''],
      instruments: [''],
      website: ['', [Validators.pattern('https?://.+')]],
      profilePictureUrl: [''],
    });
  }

  ngOnInit(): void {
    if (this.user()?.id) {
      this.loadUserProfile();
    } else {
      this.router.navigate(['/auth/login']);
    }
  }

  loadUserProfile(): void {
    this.userService.getUserProfile().subscribe({
      next: (dto) => {
        console.info("User profile loaded successfully:", {dto});

        this.profileForm.patchValue({
          userName: dto.userName,
          firstName: dto.firstName,
          lastName: dto.lastName,
          email: dto.email,
          phoneNumber: dto.phoneNumber,
          bio: dto.bio,
          companyName: dto.companyName,
          dateOfBirth: dto.dateOfBirth ? new Date(dto.dateOfBirth).toISOString().split('T')[0] : '',
          musicalGenres: dto.musicalGenres,
          instruments: dto.instruments,
          website: dto.website,
          profilePictureUrl: dto.profilePictureUrl,
        });

        // Handle profile picture - backend now returns resolved URL or null/empty
        // The backend FileUrlResolver service converts file IDs to accessible URLs
        this.profilePicturePreview = dto.profilePictureUrl || '';

        // Generate fallback avatar text for when no profile picture is available
        const fallbackName = this.profileForm.value.userName || dto.userName || dto.email || '';
        this.userTextAvatar = generateUserAvatarTextByUserName(fallbackName);

        console.info("Profile picture preview set:", this.profilePicturePreview);
      },
      error: (err) => {
        this.errorMessage = err.message || 'Failed to load profile. Please try again.';
        console.error('Profile load error:', err);
      },
    });
  }

  onFileChange(event: Event): void {
    const input = event.target as HTMLInputElement;
    if (input.files && input.files.length > 0) {
      const file = input.files[0];
      this.userService.uploadProfilePicture(file).subscribe({
        next: (url) => {
          this.profilePicturePreview = url;
          this.profileForm.patchValue({ profilePictureUrl: url });
        },
        error: (err) => {
          this.errorMessage = err.message || 'Failed to upload profile picture.';
          console.error('Upload error:', err);
        },
      });
    }
  }

  /**
   * Returns the appropriate avatar image URL.
   * If profilePicturePreview is available, use it.
   * Otherwise, generate a fallback avatar using the text avatar service.
   */
  getAvatarImageUrl(): string {
    if (this.profilePicturePreview && this.profilePicturePreview.trim() !== '') {
      return this.profilePicturePreview;
    }

    // Generate fallback avatar using ui-avatars service
    const avatarText = this.userTextAvatar || '??';
    return `https://ui-avatars.com/api/?name=${encodeURIComponent(avatarText)}&background=random&color=fff&size=128`;
  }

  /**
   * Returns appropriate alt text for the avatar image.
   */
  getAvatarAltText(): string {
    const userName = this.profileForm.value.userName || 'User';
    return `${userName}'s profile picture`;
  }

  /**
   * Handles image loading errors by falling back to the generated avatar.
   */
  onImageError(event: Event): void {
    const img = event.target as HTMLImageElement;
    const avatarText = this.userTextAvatar || '??';
    img.src = `https://ui-avatars.com/api/?name=${encodeURIComponent(avatarText)}&background=random&color=fff&size=128`;
  }

  onSubmit(): void {
    if (this.profileForm.invalid) {
      this.errorMessage = 'Please fill out all required fields correctly.';
      return;
    }

    this.isSubmitting = true;
    this.errorMessage = null;
    this.successMessage = null;

    const updatedProfile: Partial<UserProfileDto> = {
      ...this.profileForm.value,
      dateOfBirth: this.profileForm.value.dateOfBirth ? new Date(this.profileForm.value.dateOfBirth) : undefined,
    };

    console.info("Updating user profile with data:", updatedProfile);

    this.userService.updateUserProfile(updatedProfile).subscribe({
      next: () => {
        this.successMessage = 'Profile updated successfully!';
        this.isSubmitting = false;
        console.info("Profile update completed successfully");

        // Optionally reload the profile to get any server-side updates
        // This ensures we have the latest data including any resolved URLs
        setTimeout(() => {
          this.loadUserProfile();
        }, 1000);
      },
      error: (err) => {
        this.errorMessage = err.message || 'Failed to update profile. Please try again.';
        this.isSubmitting = false;
        console.error('Update error:', err);
      },
    });
  }

  cancel(): void {
    this.router.navigate(['/']);
  }
}
