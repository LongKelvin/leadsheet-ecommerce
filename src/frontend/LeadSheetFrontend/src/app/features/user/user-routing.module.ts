import { NgModule } from '@angular/core';
import { RouterModule, Routes } from '@angular/router';
import { UserInformationComponent } from '../user/components/user-information/user-information.component';
import { ChangePasswordComponent } from './components/change-password/change-password.component';
const routes: Routes = [
  { path: 'profile', component: UserInformationComponent },
  { path: 'change-password', component: ChangePasswordComponent,},
  { path: '', redirectTo: 'login', pathMatch: 'full' },
];

@NgModule({
  imports: [RouterModule.forChild(routes)],
  exports: [RouterModule]
})
export class UserRoutingModule {}
