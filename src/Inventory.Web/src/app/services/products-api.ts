import { HttpClient, HttpParams } from '@angular/common/http';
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

export interface PagedResult<T> {
  items: T[];
  total: number;
}

export interface ProductQuery {
  search?: string;
  supplierId?: number;
  page: number;
  pageSize: number;
  sortBy?: 'name' | 'sku' | 'createdAt';
  desc?: boolean;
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
  avgPrice: number | null;
  offers: ProductOffer[];
}

export interface OfferRequest {
  supplierId: number;
  lotNumber: string;
  price: number;
  stock: number;
}

export interface SaveProductRequest {
  name: string;
  description: string;
  sku: string;
  offers: OfferRequest[];
}

@Injectable({ providedIn: 'root' })
export class ProductsApi {
  private http = inject(HttpClient);
  private url = ENDPOINTS.products

  guardar(product: SaveProductRequest){
    return this.http.post<unknown>(this.url, product);
  }

  obtenerPorId(id: number) {
    return this.http.get<Product>(`${this.url}/${id}`);
  }

 actualizar(id: number, data: SaveProductRequest) {
   return this.http.put<unknown>(`${this.url}/${id}`, data);
 }

 eliminar(id: number) {
   return this.http.delete<void>(`${this.url}/${id}`);
 }

  obtener(q: ProductQuery) {
    let params = new HttpParams()
      .set('page', q.page)
      .set('pageSize', q.pageSize);

    if(q.search) params = params.set('search', q.search);
    if(q.supplierId) params = params.set('supplierId', q.supplierId);
    if(q.sortBy) params = params.set('sortBy', q.sortBy);
    if(q.desc) params = params.set('desc', q.desc.toString());

    return this.http.get<PagedResult<Product>>(this.url, { params });
  }
}
