import { Component, computed, DestroyRef, inject, OnInit, signal } from '@angular/core';
import { Product, ProductsApi } from '../services/products-api';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { debounceTime, distinctUntilChanged, Subject } from 'rxjs';
import { Router } from '@angular/router';
import { Auth } from '../services/auth';

type Columna = 'name' | 'sku' | 'createdAt';

@Component({
  selector: 'app-products',
  standalone: false,
  templateUrl: './products.html',
  styleUrl: './products.css'
})
export class Products implements OnInit {

  private api = inject(ProductsApi);
  private auth = inject(Auth);
  private router = inject(Router);
  private destroyRef = inject(DestroyRef);
  private buscar$ = new Subject<string>();

  products = signal<Product[]>([]);
  total = signal(0);
  page = signal(1);
  cargando = signal(false);
  error = signal('');

  pageSize = 10;
  search = '';
  sortBy: Columna = 'name';
  desc = false;

  totalPages = computed(() => Math.max(1, Math.ceil(this.total() / this.pageSize)));

  ngOnInit() {
    this.buscar$
      .pipe(debounceTime(400), distinctUntilChanged(), takeUntilDestroyed(this.destroyRef))
      .subscribe(texto => {
        this.search = texto;
        this.page.set(1);
        this.cargar();
      });

    this.cargar();
  }
  cargar() {
    this.cargando.set(true);
    this.error.set('');

    this.api.obtener({
      search: this.search,
      page: this.page(),
      pageSize: this.pageSize,
      sortBy: this.sortBy,
      desc: this.desc
    }).subscribe({
      next: data => {
        this.products.set(data.items);
        this.total.set(data.total);
        this.cargando.set(false);
      },
      error: () => {
        this.error.set('No se pudieron cargar los productos');
        this.cargando.set(false);
      }
    });
  }
  onBuscar(e: Event) {
    this.buscar$.next((e.target as HTMLInputElement).value.trim());
  }

  ordenar(col: Columna) {
    if (this.sortBy === col) {
      this.desc = !this.desc;
    } else {
      this.sortBy = col;
      this.desc = false;
    }
    this.page.set(1);
    this.cargar();
  }

  icono(col: Columna) {
    return this.sortBy === col ? (this.desc ? '▼' : '▲') : '';
  }

  irA(p: number) {
    if (p < 1 || p > this.totalPages()) return;
    this.page.set(p);
    this.cargar();
  }

  eliminar(p: Product) {
    if (!confirm(`¿Eliminar "${p.name}"? Esta acción no se puede deshacer.`)) return;

    this.api.eliminar(p.id).subscribe({
      next: () => {
        if(this.products().length === 1 && this.page() > 1) {
          this.page.update(n => n - 1);
        }
        this.cargar();
      },
      error: (err) => {
        this.error.set(err.error.detail ?? 'No fue posible eliminar el producto');
      }
    });
  }
}
