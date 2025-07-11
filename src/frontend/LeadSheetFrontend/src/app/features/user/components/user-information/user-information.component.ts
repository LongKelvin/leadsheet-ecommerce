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
  profilePicturePreview: string | null = null;
  errorMessage: string | null = null;
  successMessage: string | null = null;
  isSubmitting = false;

  // userTextAvatar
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

        console.info("user profile: ", {dto})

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
        this.profilePicturePreview = dto.profilePictureUrl || '';

        this.userTextAvatar = generateUserAvatarTextByUserName(this.profileForm.value.userName);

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

    this.userService.updateUserProfile(updatedProfile).subscribe({
      next: () => {
        this.successMessage = 'Profile updated successfully!';
        this.isSubmitting = false;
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
