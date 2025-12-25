import { NgModule } from '@angular/core';
import { RouterModule, Routes } from '@angular/router';
import { UserInformationComponent } from '../user/components/user-information/user-information.component';
import { ChangePasswordComponent } from './components/change-password/change-password.component';
import { AuthDebugComponent } from './components/auth-debug/auth-debug.component';

const routes: Routes = [
  { path: 'profile', component: UserInformationComponent },
  { path: 'change-password', component: ChangePasswordComponent },
  { path: 'debug', component: AuthDebugComponent },
  { path: '', redirectTo: 'login', pathMatch: 'full' },
];

@NgModule({
  imports: [RouterModule.forChild(routes)],
  exports: [RouterModule]
})
export class UserRoutingModule {}
