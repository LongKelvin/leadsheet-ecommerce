import { Component } from '@angular/core';
import { CommonModule } from '@angular/common';
import { Router } from '@angular/router';

interface StatCard {
  label: string;
  value: string | number;
  icon: string;
  trend?: {
    value: number;
    isPositive: boolean;
  };
  color: 'primary' | 'secondary' | 'success' | 'warning';
}

interface RecentActivity {
  id: string;
  title: string;
  type: 'created' | 'updated' | 'published' | 'sold';
  timestamp: Date;
  details?: string;
}

interface QuickAction {
  label: string;
  icon: string;
  route: string;
  color: 'primary' | 'secondary';
}

@Component({
  selector: 'app-dashboard-overview',
  standalone: true,
  imports: [CommonModule],
  templateUrl: './dashboard-overview.component.html',
  styleUrls: ['./dashboard-overview.component.css']
})
export class DashboardOverviewComponent {
  selectedPeriod = '7d';
  timePeriods = ['7d', '30d', '3m', '1y'];

  statisticsCards: StatCard[] = [
    {
      label: 'Total Leadsheets',
      value: 24,
      icon: `<svg viewBox="0 0 20 20" fill="currentColor">
        <path d="M9 2a1 1 0 000 2h2a1 1 0 100-2H9z"/>
        <path fill-rule="evenodd" d="M4 5a2 2 0 012-2v1a1 1 0 102 0V3a2 2 0 012 0h.586A2 2 0 0112 3H9a2 2 0 00-2 2v.586A2 2 0 015 7H4a2 2 0 00-2 2v6a2 2 0 002 2h10a2 2 0 002-2V9a2 2 0 00-2-2h-1a2 2 0 01-2-2V5z" clip-rule="evenodd"/>
      </svg>`,
      trend: { value: 12, isPositive: true },
      color: 'primary'
    },
    {
      label: 'Total Downloads',
      value: '1.2k',
      icon: `<svg viewBox="0 0 20 20" fill="currentColor">
        <path fill-rule="evenodd" d="M3 17a1 1 0 011-1h12a1 1 0 110 2H4a1 1 0 01-1-1zm3.293-7.707a1 1 0 011.414 0L9 10.586V3a1 1 0 112 0v7.586l1.293-1.293a1 1 0 111.414 1.414l-3 3a1 1 0 01-1.414 0l-3-3a1 1 0 010-1.414z" clip-rule="evenodd"/>
      </svg>`,
      trend: { value: 8, isPositive: true },
      color: 'success'
    },
    {
      label: 'Revenue',
      value: '$486',
      icon: `<svg viewBox="0 0 20 20" fill="currentColor">
        <path d="M8.433 7.418c.155-.103.346-.196.567-.267v1.698a2.305 2.305 0 01-.567-.267C8.07 8.34 8 8.114 8 8c0-.114.07-.34.433-.582zM11 12.849v-1.698c.22.071.412.164.567.267.364.243.433.468.433.582 0 .114-.07.34-.433.582a2.305 2.305 0 01-.567.267z"/>
        <path fill-rule="evenodd" d="M10 18a8 8 0 100-16 8 8 0 000 16zm1-13a1 1 0 10-2 0v.092a4.535 4.535 0 00-1.676.662C6.602 6.234 6 7.009 6 8c0 .99.602 1.765 1.324 2.246.48.32 1.054.545 1.676.662v1.941c-.391-.127-.68-.317-.843-.504a1 1 0 10-1.51 1.31c.562.649 1.413 1.076 2.353 1.253V15a1 1 0 102 0v-.092a4.535 4.535 0 001.676-.662C13.398 13.766 14 12.991 14 12c0-.99-.602-1.765-1.324-2.246A4.535 4.535 0 0011 9.092V7.151c.391.127.68.317.843.504a1 1 0 101.511-1.31c-.563-.649-1.413-1.076-2.354-1.253V5z" clip-rule="evenodd"/>
      </svg>`,
      trend: { value: 15, isPositive: true },
      color: 'warning'
    },
    {
      label: 'Avg. Rating',
      value: 4.8,
      icon: `<svg viewBox="0 0 20 20" fill="currentColor">
        <path d="M9.049 2.927c.3-.921 1.603-.921 1.902 0l1.07 3.292a1 1 0 00.95.69h3.462c.969 0 1.371 1.24.588 1.81l-2.8 2.034a1 1 0 00-.364 1.118l1.07 3.292c.3.921-.755 1.688-1.54 1.118l-2.8-2.034a1 1 0 00-1.175 0l-2.8 2.034c-.784.57-1.838-.197-1.539-1.118l1.07-3.292a1 1 0 00-.364-1.118L2.98 8.72c-.783-.57-.38-1.81.588-1.81h3.461a1 1 0 00.951-.69l1.07-3.292z"/>
      </svg>`,
      color: 'secondary'
    }
  ];

  recentActivities: RecentActivity[] = [
    {
      id: '1',
      title: 'Jazz Standard Collection',
      type: 'created',
      timestamp: new Date(Date.now() - 2 * 60 * 60 * 1000), // 2 hours ago
      details: 'New leadsheet created'
    },
    {
      id: '2',
      title: 'Autumn Leaves',
      type: 'sold',
      timestamp: new Date(Date.now() - 4 * 60 * 60 * 1000), // 4 hours ago
      details: 'Purchased by John D.'
    },
    {
      id: '3',
      title: 'Blue Moon',
      type: 'updated',
      timestamp: new Date(Date.now() - 6 * 60 * 60 * 1000), // 6 hours ago
      details: 'Price updated'
    },
    {
      id: '4',
      title: 'Summertime',
      type: 'published',
      timestamp: new Date(Date.now() - 24 * 60 * 60 * 1000), // 1 day ago
      details: 'Made available for purchase'
    }
  ];

  quickActions: QuickAction[] = [
    {
      label: 'Create New Leadsheet',
      icon: `<svg viewBox="0 0 20 20" fill="currentColor">
        <path fill-rule="evenodd" d="M10 3a1 1 0 011 1v5h5a1 1 0 110 2h-5v5a1 1 0 11-2 0v-5H4a1 1 0 110-2h5V4a1 1 0 011-1z" clip-rule="evenodd"/>
      </svg>`,
      route: '/leadsheets/create',
      color: 'primary'
    },
    {
      label: 'Upload Files',
      icon: `<svg viewBox="0 0 20 20" fill="currentColor">
        <path fill-rule="evenodd" d="M3 17a1 1 0 011-1h12a1 1 0 110 2H4a1 1 0 01-1-1zM6.293 6.707a1 1 0 010-1.414l3-3a1 1 0 011.414 0l3 3a1 1 0 01-1.414 1.414L11 5.414V13a1 1 0 11-2 0V5.414L7.707 6.707a1 1 0 01-1.414 0z" clip-rule="evenodd"/>
      </svg>`,
      route: '/leadsheets',
      color: 'secondary'
    },
    {
      label: 'View Analytics',
      icon: `<svg viewBox="0 0 20 20" fill="currentColor">
        <path d="M2 11a1 1 0 011-1h2a1 1 0 011 1v5a1 1 0 01-1 1H3a1 1 0 01-1-1v-5zM8 7a1 1 0 011-1h2a1 1 0 011 1v9a1 1 0 01-1 1H9a1 1 0 01-1-1V7zM14 4a1 1 0 011-1h2a1 1 0 011 1v12a1 1 0 01-1 1h-2a1 1 0 01-1-1V4z"/>
      </svg>`,
      route: '/leadsheets',
      color: 'secondary'
    }
  ];

  constructor(private router: Router) {}

  formatRelativeTime(timestamp: Date): string {
    const now = new Date();
    const diffInMs = now.getTime() - timestamp.getTime();
    const diffInHours = Math.floor(diffInMs / (1000 * 60 * 60));
    const diffInDays = Math.floor(diffInHours / 24);

    if (diffInHours < 1) {
      return 'Just now';
    } else if (diffInHours < 24) {
      return `${diffInHours}h ago`;
    } else if (diffInDays < 7) {
      return `${diffInDays}d ago`;
    } else {
      return timestamp.toLocaleDateString();
    }
  }

  navigateToAction(route: string): void {
    this.router.navigate([route]);
  }

  viewAllActivity(): void {
    // Navigate to activity page or show modal
    console.log('View all activity');
  }
}