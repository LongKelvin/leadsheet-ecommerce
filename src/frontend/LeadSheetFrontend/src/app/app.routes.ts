import { NgModule } from '@angular/core';
import { RouterModule, Routes } from '@angular/router';
import { HomeComponent } from './features/home/home.component';


export const routes: Routes = [
  { path: '', component: HomeComponent, pathMatch: 'full' },
  { path: 'home', component: HomeComponent },
  {
    path: 'auth',
    loadChildren: () => import('./features/auth/auth-routing.module').then(m => m.AuthRoutingModule)
  },
  {
    path: 'user',
    loadChildren: () => import('./features/user/user-routing.module').then(m => m.UserRoutingModule)
  },
  {
    path: 'leadsheets',
    loadChildren: () => import('./features/leadsheet/leadsheet-routing.module').then(m => m.LeadsheetRoutingModule)
  }
  // Add other routes (e.g., products, cart) as needed
];


@NgModule({
  imports: [RouterModule.forRoot(routes)],
  exports: [RouterModule]
})
export class AppRoutingModule {}
