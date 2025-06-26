import { CommonModule, DOCUMENT } from '@angular/common';
import { Component, Inject, OnInit, Renderer2 } from '@angular/core';
import { Router } from '@angular/router';
import { isPlatformBrowser } from '@angular/common';
import { PLATFORM_ID } from '@angular/core';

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

  constructor(
    private renderer: Renderer2,
    @Inject(DOCUMENT) private document: Document,
    private router: Router,
    @Inject(PLATFORM_ID) private platformId: Object
  ) {}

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
    this.router.navigate([path]).catch(err => console.error('Navigation error:', err));
  }

  logout(): void {
    this.router.navigate(['/user/login']);
  }
}
