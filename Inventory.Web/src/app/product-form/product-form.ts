import { Component, inject, OnInit, signal } from '@angular/core';
import { ProductOffer, ProductsApi, SaveProductRequest } from '../services/products-api';
import { Supplier, SuppliersApi } from '../services/suppliers-api';
import { FormBuilder, Validators } from '@angular/forms';
import { ActivatedRoute,Router } from '@angular/router';
import { ChangeDetectorRef } from '@angular/core';

@Component({
  selector: 'app-product-form',
  standalone: false,
  styleUrl: './product-form.css',
  templateUrl: './product-form.html',
})
export class ProductForm implements OnInit {
   private fb = inject(FormBuilder);
   private suppliersApi = inject(SuppliersApi);
   private productsApi = inject(ProductsApi);
   private router = inject(Router);
   private route = inject(ActivatedRoute);
   private cdr = inject(ChangeDetectorRef);


   suppliers = signal<Supplier[]>([]);
   guardando = signal(false);
   error = signal('');
   editId = signal<number | null>(null);

   form = this.fb.nonNullable.group({
     name: ['',[Validators.required, Validators.minLength(2), Validators.maxLength(150)]],
     description: ['',[Validators.maxLength(500)]],
     sku: ['',[Validators.required, Validators.minLength(5), Validators.maxLength(50)]],
     offers: this.fb.array([this.nuevaListaPrecio()]),
   })

   agregarListaPrecio() {
     this.offers.push(this.nuevaListaPrecio());
   }

  quitarListaPrecio(i: number) {
    if (this.offers.length > 1) this.offers.removeAt(i);
  }

  get offers() {
    return this.form.controls.offers;
  }

   private nuevaListaPrecio(oferta?: ProductOffer) {
     return this.fb.nonNullable.group({
       supplierId: [oferta?.supplierId ?? 0,[Validators.min(1)]],
       lotNumber: [oferta?.lotNumber ?? '',[Validators.required, Validators.minLength(2), Validators.maxLength(50)]],
       price: [oferta?.price ?? 0,[Validators.min(0.01)]],
       stock: [oferta?.stock ?? 0,[Validators.min(0)]]
     });
   }

   guardar(){
     if (this.form.invalid) {
       this.form.markAllAsTouched();
       return;
     }

     this.guardando.set(true);
     this.error.set('');

     const body: SaveProductRequest = this.form.getRawValue();
     const id = this.editId();
     const peticion = id ? this.productsApi.actualizar(id, body) : this.productsApi.guardar(body);

     peticion.subscribe({
       next: () => {
         this.guardando.set(false);
         this.router.navigate(['/products']);
       },
       error: (err) => {
         this.guardando.set(false);
         this.error.set(err.error.detail);
       }
     });
   }

   ngOnInit(): void {
        this.suppliersApi.obtener().subscribe({
          next: (suppliers) => this.suppliers.set(suppliers),
          error: () => this.error.set('Error al cargar los proveedores.')
        });

        const id = this.route.snapshot.paramMap.get('id');
        if(id) {
          this.editId.set(Number(id));
          this.cargarProducto(Number(id));
        }
   }

   private cargarProducto(id: number) {
      this.productsApi.obtenerPorId(id).subscribe({
        next: (product) => {
          this.form.patchValue({
            name: product.name,
            description: product.description,
            sku: product.sku,
          });
          this.form.setControl('offers', this.fb.array(
            product.offers.length
              ? product.offers.map(o => this.nuevaListaPrecio(o))
              : [this.nuevaListaPrecio()]
          ));
          this.cdr.markForCheck();
        },
        error: () => this.error.set('Error al cargar el producto.')
      });
   }
}
