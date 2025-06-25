import { CommonModule } from '@angular/common';
import { Component } from '@angular/core';
import { Router } from '@angular/router';

@Component({
  selector: 'app-header',
  templateUrl: './header.component.html',
  styleUrls: ['./header.component.css'],
  imports: [CommonModule]
})
export class HeaderComponent {
  navItems = [
    { label: 'Home', path: '/' },
    { label: 'New Releases', path: '/leadsheet/new-releases' },
    { label: 'Top Sellers', path: '/leadsheet/top-sellers' },
    { label: 'Genres', path: '/leadsheet/genres' },
    { label: 'Instruments', path: '/leadsheet/instruments' },
    { label: 'Collections', path: '/leadsheet/collections' },
  ];

  constructor(private router: Router) {}

  navigate(path: string): void {
    this.router.navigate([path]);
  }

  logout(): void {
    this.router.navigate(['/user/login']);
  }
}
