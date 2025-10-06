import { CommonModule, DOCUMENT } from '@angular/common';
import { computed, HostListener, Signal } from '@angular/core';
import { Component, Inject, OnInit, Renderer2 } from '@angular/core';
import { Router } from '@angular/router';
import { isPlatformBrowser } from '@angular/common';
import { PLATFORM_ID } from '@angular/core';
import { AuthService } from '../../../core/services/auth.service';
import { UserService } from '../../../core/services/user.service';
import { AuthUser } from '../../../core/models/auth.models';
import { generateUserAvatarTextByUserName } from '../../utils/user.utils';

@Component({
  selector: 'app-header',
  standalone: true,
  templateUrl: './header.component.html',
  styleUrls: ['./header.component.css'],
  imports: [CommonModule],
})
export class HeaderComponent implements OnInit {

  navItems = [
    { label: 'Home', path: '/' },
    { label: 'New Releases', path: '/leadsheet/new-releases' },
    { label: 'Top Sellers', path: '/leadsheet/top-sellers' },
    { label: 'Genres', path: '/leadsheet/genres' },
    { label: 'Instruments', path: '/leadsheet/instruments' },
    { label: 'Collections', path: '/leadsheet/collections' },
  ];

  isDarkMode = false; // Default to light mode
  user: Signal<AuthUser | null>;
  isContextMenuOpen = false; // Track context menu visibility
  userAvatarText = 'AV'; // Default value

  constructor(
    private renderer: Renderer2,
    @Inject(DOCUMENT) private document: Document,
    private router: Router,
    @Inject(PLATFORM_ID) private platformId: Object,
    private authService: AuthService,
    private userService: UserService
  ) {
    this.user = this.authService.currentUser;

    // Generate avatar text initially
    let currentUser = this.user();
    this.userAvatarText = generateUserAvatarTextByUserName(currentUser?.userName ?? '');
  }

  ngOnInit(): void {
    if (isPlatformBrowser(this.platformId)) {
      const savedTheme = localStorage.getItem('theme');
      if (savedTheme) {
        this.isDarkMode = savedTheme === 'dark';
      } else {
        this.isDarkMode = window.matchMedia(
          '(prefers-color-scheme: dark)'
        ).matches;
      }
      this.applyTheme();
    }

    // Subscribe to user changes to update avatar
    this.authService.currentUser$.subscribe(user => {
      if (user) {
        this.userAvatarText = generateUserAvatarTextByUserName(user.userName ?? '');
      }
    });
  }

  /**
   * Returns the appropriate avatar image URL.
   * If user has a profile picture, use it. Otherwise, generate a fallback avatar.
   */
  getAvatarImageUrl(): string {
    const currentUser = this.user();
    
    console.log('getAvatarImageUrl - currentUser:', currentUser);
    console.log('getAvatarImageUrl - profilePictureUrl:', currentUser?.profilePictureUrl);
    
    if (currentUser?.profilePictureUrl && currentUser.profilePictureUrl.trim() !== '') {
      console.log('Using real profile picture:', currentUser.profilePictureUrl);
      return currentUser.profilePictureUrl;
    }

    // Generate fallback avatar using ui-avatars service
    const avatarText = this.userAvatarText || '??';
    const fallbackUrl = `https://ui-avatars.com/api/?name=${encodeURIComponent(avatarText)}&background=random&color=fff`;
    console.log('Using fallback avatar:', fallbackUrl);
    return fallbackUrl;
  }

  /**
   * Handles image loading errors by falling back to the generated avatar.
   */
  onImageError(event: Event): void {
    const img = event.target as HTMLImageElement;
    const avatarText = this.userAvatarText || '??';
    img.src = `https://ui-avatars.com/api/?name=${encodeURIComponent(avatarText)}&background=random&color=fff`;
  }

  isAuthenticated() {
    return this.authService.isAuthenticated();
  }

  toggleTheme(): void {
    this.isDarkMode = !this.isDarkMode;
    this.applyTheme();

    if (isPlatformBrowser(this.platformId)) {
      localStorage.setItem('theme', this.isDarkMode ? 'dark' : 'light');
    }
  }

  private applyTheme(): void {
    const theme = this.isDarkMode ? 'dark' : 'light';
    this.renderer.setAttribute(
      this.document.documentElement,
      'data-theme',
      theme
    );

    // add/remove dark class for Tailwind CSS compatibility
    if (this.isDarkMode) {
      this.renderer.addClass(this.document.documentElement, 'dark');
    } else {
      this.renderer.removeClass(this.document.documentElement, 'dark');
    }
  }

  navigate(path: string) {
    console.log('Navigating to:', path); // Debug log
    this.router
      .navigate([path])
      .catch((err) => console.error('Navigation error:', err));
  }

   navigateToProfile() {
    this.navigate("user/profile")
    this.closeContextMenu();
  }

  navigateToLeadsheetWorkspace(): void {
    this.navigate("/leadsheets");
    this.closeContextMenu();
  }

  logout(): void {
    this.authService.logout().subscribe({
      next: () => {
        console.log('Logged out successfully');
        this.router.navigate(['/auth/login']);
      },
      error: (err) => console.error('Logout error:', err),
    });
  }

  toggleContextMenu(): void {
    console.info('toggleContextMenu clicked');
    this.isContextMenuOpen = !this.isContextMenuOpen;
  }

  closeContextMenu(): void {
    this.isContextMenuOpen = false;
  }

  // Close context menu when clicking outside
  @HostListener('document:click', ['$event'])
  onClickOutside(event: MouseEvent) {
    const target = event.target as HTMLElement;
    // Check if the click is outside the user-info area and the context menu
    if (
      this.isContextMenuOpen &&
      !target.closest('.user-info') &&
      !target.closest('.context-menu')
    ) {
      this.isContextMenuOpen = false;
    }
  }
}
