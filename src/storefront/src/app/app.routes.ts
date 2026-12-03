import { Routes } from '@angular/router';

export const routes: Routes = [
  { path: '', title: 'Zrnko — výberová káva z malej pražiarne', loadComponent: () => import('./pages/home/home').then((m) => m.HomePage) },
  { path: 'obchod', title: 'Obchod — Zrnko', loadComponent: () => import('./pages/catalog/catalog').then((m) => m.CatalogPage) },
  { path: 'produkt/:slug', loadComponent: () => import('./pages/product/product').then((m) => m.ProductPage) },
  { path: 'kosik', title: 'Košík — Zrnko', loadComponent: () => import('./pages/cart/cart').then((m) => m.CartPage) },
  { path: 'pokladna', title: 'Pokladňa — Zrnko', loadComponent: () => import('./pages/checkout/checkout').then((m) => m.CheckoutPage) },
  { path: 'objednavka/:id', title: 'Ďakujeme za objednávku — Zrnko', loadComponent: () => import('./pages/confirmation/confirmation').then((m) => m.ConfirmationPage) },
  { path: 'ucet', title: 'Môj účet — Zrnko', loadComponent: () => import('./pages/account/account').then((m) => m.AccountPage) },
  { path: 'ops/traffic', title: 'Simulácia nákupov — Zrnko', loadComponent: () => import('./pages/ops/traffic').then((m) => m.OpsTrafficPage) },
  { path: 'ops', title: 'Ops — Zrnko', loadComponent: () => import('./pages/ops/ops').then((m) => m.OpsPage) },
  { path: '**', title: 'Stránka neexistuje — Zrnko', loadComponent: () => import('./pages/not-found/not-found').then((m) => m.NotFoundPage) },
];
