import { Routes } from '@angular/router';
import { HomeComponent } from './features/home/home.component';
import { authGuard } from './core/guards/auth.guard';

export const routes: Routes = [
  { path: '', component: HomeComponent, pathMatch: 'full' },
  { path: 'home', component: HomeComponent },
  { path: 'confirm-email', redirectTo: '/auth/confirm-email', pathMatch: 'full' },
  {
    path: 'catalog',
    loadComponent: () => import('./features/leadsheet/components/leadsheet-public-catalog/leadsheet-public-catalog.component').then(m => m.LeadsheetPublicCatalogComponent)
  },
  {
    path: 'leadsheet/:id',
    loadComponent: () => import('./features/leadsheet-product-detail/leadsheet-product-detail.component').then(m => m.LeadsheetProductDetailComponent)
  },
  {
    path: 'auth',
    loadChildren: () => import('./features/auth/auth-routing.module').then(m => m.AuthRoutingModule)
  },
  {
    path: 'user',
    canActivate: [authGuard],
    loadChildren: () => import('./features/user/user-routing.module').then(m => m.UserRoutingModule)
  },
  {
    path: 'leadsheets',
    canActivate: [authGuard],
    loadChildren: () => import('./features/leadsheet/leadsheet.module').then(m => m.LeadsheetModule)
  },
  {
    path: 'cart',
    loadComponent: () => import('./features/order/components/cart/cart.component').then(m => m.CartComponent)
  },
  {
    path: 'checkout/payment/:orderId',
    loadComponent: () => import('./features/order/components/checkout-payment/checkout-payment.component').then(m => m.CheckoutPaymentComponent)
  },
  {
    path: 'orders/:id',
    canActivate: [authGuard],
    loadComponent: () => import('./features/order/components/order-detail/order-detail.component').then(m => m.OrderDetailComponent)
  },
  {
    path: 'order/:orderId/thank-you',
    loadComponent: () => import('./features/order/components/order-thank-you/order-thank-you.component').then(m => m.OrderThankYouComponent)
  }
];
