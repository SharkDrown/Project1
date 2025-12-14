import { Routes } from '@angular/router';
import { UserLayoutComponent } from './layouts/user-layout/user-layout.component';
import { AdminLayoutComponent } from './layouts/admin-layout/admin-layout.component';
import { HomeComponent } from './pages/home/home.component';
import { AboutComponent } from './pages/about/about.component';
import { SearchComponent } from './pages/search/search.component';
import { HistoryComponent } from './pages/history/history.component';
import { ReserveComponent } from './pages/reserve/reserve.component';
import { ReportsComponent } from './pages/reports/reports.component';
import { InfoComponent } from './pages/info/info.component';
import { ReviewComponent } from './pages/info/review/review.component';
import { SettingComponent } from './pages/info/setting/setting.component';
import { ContentComponent } from './pages/info/content/content.component';
import { AdminGuard } from './guards/admin.guard';
import { UserGuard } from './guards/user.guard';
import {LoginGuard} from './guards/login.guard';
import { PaymentReturnComponent } from './payment/payment-return.component';
export const routes: Routes = [
  {
    path: '',
    component: UserLayoutComponent,
    children: [

      { path: '', component: HomeComponent },
      { path: 'about', component: AboutComponent },
      { path: 'search', component: SearchComponent },
      { path: 'payment-return', component: PaymentReturnComponent },
      //  Trang chi tiết sách
      { 
       path: 'book-detail/:id', 
      loadComponent: () =>
        import('./pages/book-detail/book-detail.component').then(m => m.BookDetailComponent)
      },
      // các trang yêu cầu đăng nhập
      // { path: 'login', component: LoginComponent },
      // { path: 'register', component: RegisterComponent },
      // ✅ các trang yêu cầu đăng nhập
      { path: 'reserve', component: ReserveComponent, canActivate: [UserGuard] },
      { path: 'history', component: HistoryComponent, canActivate: [UserGuard] },
      { path: 'reports', component: ReportsComponent, canActivate: [UserGuard] },
      { path: 'notices', loadComponent: () => import('./notices/notices.component').then(m => m.NoticesComponent), canActivate: [UserGuard] },

      // load lazy cho register & login
      {
        path: 'register',
        canActivate: [LoginGuard],
        loadComponent: () =>
          import('./pages/register/register.component').then(m => m.RegisterComponent)
      },
      {
        path: 'login',
        canActivate: [LoginGuard],
        loadComponent: () =>
          import('./pages/login/login.component').then(m => m.LoginComponent)
      },
      {
        path: 'info',
        component: InfoComponent, canActivate: [UserGuard],
        children: [
          { path: '', component: ContentComponent },
          { path: 'review', component: ReviewComponent },
          { path: 'setting', component: SettingComponent }
        ]
      }
    ]
  },
  {
    path: 'admin',
    component: AdminLayoutComponent,
    canActivate: [AdminGuard],
    children: [
      {
        path: 'admin',
        loadComponent: () =>
          import('./admin-pages/dashboard/dashboard.component').then(
            (m) => m.DashboardComponent
          ),
      },
      {
        path: 'admin/books',
        loadComponent: () =>
          import('./admin-pages/books/books.component').then(
            (m) => m.BooksComponent
          ),
      },
      {
        path: 'admin/accounts',
        loadComponent: () =>
          import('./admin-pages/accounts/accounts.component').then(
            (m) => m.AccountsComponent
          ),
      },
      {
        path: 'admin/borrow',
        loadComponent: () =>
          import('./admin-pages/borrow/borrow.component').then(
            (m) => m.BorrowComponent
          ),
      },
      {
        path: 'admin/return',
        loadComponent: () =>
          import('./admin-pages/return/return.component').then(
            (m) => m.ReturnComponent
          ),
      },
      {
        path: 'admin/announcement',
        loadComponent: () =>
          import('./admin-pages/announcement/announcement.component').then(
            (m) => m.AnnouncementComponent
          ),
      },
      {
        path: 'admin/categories',
        loadComponent: () =>
          import('./admin-pages/categories/categories.component').then(
            (m) => m.CategoriesComponent
          ),
      },
      {
        path: 'admin/notices',
        loadComponent: () =>
          import('./notices/notices.component').then(
            (m) => m.NoticesComponent
          ),
      },
    ],
  },
];
