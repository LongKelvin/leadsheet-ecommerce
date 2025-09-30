import { NgModule } from '@angular/core';
import { RouterModule, Routes } from '@angular/router';
import { LeadsheetWorkspaceComponent } from './components/leadsheet-workspace/leadsheet-workspace.component';
import { LeadsheetListComponent } from './components/leadsheet-list/leadsheet-list.component';
import { LeadsheetCreateComponent } from './components/leadsheet-create/leadsheet-create.component';

const routes: Routes = [
  { 
    path: '', 
    component: LeadsheetWorkspaceComponent,
    children: [
      { path: '', component: LeadsheetListComponent },
      { path: 'create', component: LeadsheetCreateComponent },
      { path: 'list', redirectTo: '', pathMatch: 'full' }
    ]
  }
];

@NgModule({
  imports: [RouterModule.forChild(routes)],
  exports: [RouterModule]
})
export class LeadsheetRoutingModule {}