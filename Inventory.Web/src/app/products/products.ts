import { Component, computed, inject, OnInit, signal } from '@angular/core';
import { Product, ProductsApi } from '../services/products-api';

@Component({
  selector: 'app-products',
  standalone: false,
  templateUrl: './products.html',
  styleUrl: './products.css'
})
export class Products implements OnInit {
  private api = inject(ProductsApi);

  products = signal<Product[]>([]);
  filtro = signal('');
  cargando = signal(true);
  error = signal('');

  filtrados = computed(() => {
    const f = this.filtro().toLowerCase();
    return this.products().filter(p =>
      p.name.toLowerCase().includes(f) || p.sku.toLowerCase().includes(f));
  });

  ngOnInit() {
    this.api.obtener().subscribe({
      next: data => {
        this.products.set(data);
        this.cargando.set(false);
      },
      error: () => {
        this.error.set('No se pudieron cargar los productos');
        this.cargando.set(false);
      }
    });
  }

  buscar(e: Event) {
    this.filtro.set((e.target as HTMLInputElement).value);
  }
}
