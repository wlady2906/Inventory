import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import {ENDPOINTS } from '../constants';

export interface ProductOffer {
  id: number;
  supplierId: number;
  supplierName: string;
  lotNumber: string;
  price: number;
  stock: number;
}

export interface Product {
  id: number;
  name: string;
  description: string;
  sku: string;
  createdAtUtc: string;
  updatedAtUtc: string | null;
  totalStock: number;
  minPrice: number | null;
  maxPrice: number | null;
  offers: ProductOffer[];
}

@Injectable({ providedIn: 'root' })
export class ProductsApi {
  private http = inject(HttpClient);
  private url = ENDPOINTS.products

  obtener() {
    return this.http.get<Product[]>(this.url);
  }
}
