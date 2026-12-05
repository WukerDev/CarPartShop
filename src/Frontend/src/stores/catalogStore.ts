import { defineStore } from 'pinia';
import { api } from '@/services/api';
import type { Category, CarPart, CreatePartPayload, UpdatePartPayload, SampleVin, VinDecodeResult } from '@/types';
import i18n from '@/plugins/i18n';

const VAG_BRANDS = new Set(['volkswagen', 'vw', 'audi', 'skoda', 'seat', 'porsche', 'cupra']);

export const useCatalogStore = defineStore('catalog', {
  state: () => ({
    categories: [] as Category[],
    parts: [] as CarPart[],
    selectedCategoryId: null as number | null,
    searchQuery: '',
    minPrice: 0,
    maxPrice: 3000,
    inStockOnly: false,
    sortBy: 'name_asc' as string,
    selectedMake: (localStorage.getItem('carpart_make') || null) as string | null,
    selectedModel: (localStorage.getItem('carpart_model') || null) as string | null,
    selectedYear: (localStorage.getItem('carpart_year') ? Number(localStorage.getItem('carpart_year')) : null) as number | null,
    decodedVinSummary: (localStorage.getItem('carpart_vin_summary') || null) as string | null,
    vehicleMakes: [] as string[],
    vehicleModels: [] as string[],
    vehicleYears: [] as number[],
    sampleVins: [] as SampleVin[],
    loadingVehicles: false,
    loading: false,
    error: null as string | null,
    totalCount: 0
  }),

  getters: {
    selectedCategoryName: (state) => {
      if (!state.selectedCategoryId) return i18n.global.t('catalog.allCategoriesLabel');
      const cat = state.categories.find(c => c.id === state.selectedCategoryId);
      return cat ? cat.name : i18n.global.t('catalog.allCategoriesLabel');
    },

    hasVehicleSelected: (state) => !!state.selectedMake,

    selectedVehicleDescription: (state) => {
      if (!state.selectedMake) return '';
      const parts = [state.selectedMake];
      if (state.selectedModel) parts.push(state.selectedModel);
      if (state.selectedYear) parts.push(`(${state.selectedYear})`);
      return parts.join(' ');
    },

    filteredParts: (state) => {
      let result = [...state.parts];
      if (state.selectedCategoryId) {
        result = result.filter(p => p.categoryId === state.selectedCategoryId);
      }
      if (state.selectedMake) {
        const make = state.selectedMake.toLowerCase();
        const model = state.selectedModel ? state.selectedModel.toLowerCase() : null;
        const isVw = make === 'volkswagen' || make === 'vw';
        const isVag = VAG_BRANDS.has(make);

        result = result.filter(p => {
          const comp = (p.compatibility || '').toLowerCase();
          if (comp.includes('uniwersaln')) return true;

          const matchesMake =
            comp.includes(make) ||
            (isVw && (comp.includes('vw') || comp.includes('volkswagen'))) ||
            (isVag && comp.includes('vag'));
          if (!matchesMake) return false;

          if (model) {
            const directMatch = comp.includes(model);
            const baseToken = model.split(' ')[0];
            const vagFamilyMatch = isVag && comp.includes('vag') && baseToken.length >= 3 && comp.includes(baseToken);
            if (!directMatch && !vagFamilyMatch) return false;
          }

          return true;
        });
      }
      if (state.searchQuery && state.searchQuery.trim()) {
        const q = state.searchQuery.trim().toLowerCase();
        result = result.filter(p =>
          p.name.toLowerCase().includes(q) ||
          p.partNumber.toLowerCase().includes(q) ||
          p.manufacturer.toLowerCase().includes(q) ||
          p.compatibility.toLowerCase().includes(q)
        );
      }
      if (state.minPrice > 0) {
        result = result.filter(p => p.price >= state.minPrice);
      }
      if (state.maxPrice > 0 && state.maxPrice < 3000) {
        result = result.filter(p => p.price <= state.maxPrice);
      }
      if (state.inStockOnly) {
        result = result.filter(p => p.stockQuantity > 0);
      }

      switch (state.sortBy) {
        case 'price_asc':
          result.sort((a, b) => a.price - b.price);
          break;
        case 'price_desc':
          result.sort((a, b) => b.price - a.price);
          break;
        case 'rating_desc':
          result.sort((a, b) => b.rating - a.rating);
          break;
        case 'newest':
          result.sort((a, b) => b.id - a.id);
          break;
        default:
          result.sort((a, b) => a.name.localeCompare(b.name));
          break;
      }

      return result;
    }
  },

  actions: {
    async fetchCategories() {
      try {
        this.categories = await api.getCategories();
      } catch (err: any) {
        console.error(err);
      }
    },

    async fetchVehicleMakes() {
      if (this.vehicleMakes.length > 0) return;
      this.loadingVehicles = true;
      try {
        const [makes, samples] = await Promise.all([
          api.getVehicleMakes(),
          api.getSampleVins()
        ]);
        this.vehicleMakes = makes;
        this.sampleVins = samples;
      } catch (err: any) {
        console.error(err);
      } finally {
        this.loadingVehicles = false;
      }
    },

    /**
     * Hydrates dropdown lists for a previously saved vehicle without resetting model/year or double-fetching parts.
     */
    async hydrateSavedVehicle() {
      if (!this.selectedMake) return;
      try {
        this.vehicleModels = await api.getVehicleModels(this.selectedMake);
        if (this.selectedModel) {
          this.vehicleYears = await api.getVehicleYears(this.selectedMake, this.selectedModel);
        }
      } catch (err) {
        console.error(err);
      }
    },

    async setVehicleMake(make: string | null) {
      this.selectedMake = make;
      this.selectedModel = null;
      this.selectedYear = null;
      this.decodedVinSummary = null;
      this.vehicleModels = [];
      this.vehicleYears = [];
      localStorage.removeItem('carpart_vin_summary');
      if (make) {
        localStorage.setItem('carpart_make', make);
        localStorage.removeItem('carpart_model');
        localStorage.removeItem('carpart_year');
        try {
          this.vehicleModels = await api.getVehicleModels(make);
        } catch (err: any) {
          console.error(err);
        }
      } else {
        localStorage.removeItem('carpart_make');
        localStorage.removeItem('carpart_model');
        localStorage.removeItem('carpart_year');
      }
      await this.fetchParts();
    },

    async setVehicleModel(model: string | null) {
      this.selectedModel = model;
      this.selectedYear = null;
      this.vehicleYears = [];
      if (model && this.selectedMake) {
        localStorage.setItem('carpart_model', model);
        localStorage.removeItem('carpart_year');
        try {
          this.vehicleYears = await api.getVehicleYears(this.selectedMake, model);
        } catch (err: any) {
          console.error(err);
        }
      } else {
        localStorage.removeItem('carpart_model');
        localStorage.removeItem('carpart_year');
      }
      await this.fetchParts();
    },

    async setVehicleYear(year: number | null) {
      this.selectedYear = year;
      if (year) {
        localStorage.setItem('carpart_year', year.toString());
      } else {
        localStorage.removeItem('carpart_year');
      }
      await this.fetchParts();
    },

    async decodeVinAndSelect(vin: string): Promise<VinDecodeResult> {
      const res = await api.decodeVin(vin);
      this.selectedMake = res.make;
      localStorage.setItem('carpart_make', res.make);
      this.vehicleModels = await api.getVehicleModels(res.make);

      if (res.model && this.vehicleModels.includes(res.model)) {
        this.selectedModel = res.model;
        localStorage.setItem('carpart_model', res.model);
        this.vehicleYears = await api.getVehicleYears(res.make, res.model);
      } else {
        this.selectedModel = null;
        localStorage.removeItem('carpart_model');
        this.vehicleYears = await api.getVehicleYears(res.make);
      }

      if (res.year) {
        this.selectedYear = res.year;
        localStorage.setItem('carpart_year', String(res.year));
      }

      this.decodedVinSummary = `${res.vin} → ${res.summary}`;
      localStorage.setItem('carpart_vin_summary', this.decodedVinSummary);

      await this.fetchParts();
      return res;
    },

    async clearVehicleFilter(skipFetch = false) {
      this.selectedMake = null;
      this.selectedModel = null;
      this.selectedYear = null;
      this.decodedVinSummary = null;
      this.vehicleModels = [];
      this.vehicleYears = [];
      localStorage.removeItem('carpart_make');
      localStorage.removeItem('carpart_model');
      localStorage.removeItem('carpart_year');
      localStorage.removeItem('carpart_vin_summary');
      if (!skipFetch) {
        await this.fetchParts();
      }
    },

    async fetchParts() {
      this.loading = true;
      this.error = null;
      try {
        const res = await api.getParts({
          categoryId: this.selectedCategoryId || undefined,
          search: this.searchQuery?.trim() || undefined,
          minPrice: this.minPrice > 0 ? this.minPrice : undefined,
          maxPrice: this.maxPrice < 3000 ? this.maxPrice : undefined,
          inStockOnly: this.inStockOnly || undefined,
          carMake: this.selectedMake || undefined,
          carModel: this.selectedModel || undefined,
          carYear: this.selectedYear || undefined,
          sortBy: this.sortBy || undefined
        });
        this.parts = res.parts;
        this.totalCount = res.totalCount;
      } catch (err: any) {
        this.error = err.message || i18n.global.t('errors.catalogLoadError');
      } finally {
        this.loading = false;
      }
    },

    setCategory(categoryId: number | null, skipFetch = false) {
      this.selectedCategoryId = categoryId;
      if (!skipFetch) {
        this.fetchParts();
      }
    },

    setSearch(search: string, triggerFetch = false) {
      this.searchQuery = search || '';
      if (triggerFetch) {
        this.fetchParts();
      }
    },

    setSortBy(sortBy: string) {
      this.sortBy = sortBy;
      this.fetchParts();
    },

    async resetAllFilters() {
      this.selectedCategoryId = null;
      this.searchQuery = '';
      this.minPrice = 0;
      this.maxPrice = 3000;
      this.inStockOnly = false;
      this.sortBy = 'name_asc';
      await this.clearVehicleFilter(true);
      await this.fetchParts();
    },

    updateStock(partId: number, newStock: number) {
      const part = this.parts.find(p => p.id === partId);
      if (part) {
        part.stockQuantity = newStock;
      }
    },

    updatePartRating(partId: number, newRating: number) {
      const part = this.parts.find(p => p.id === partId);
      if (part) {
        part.rating = newRating;
      }
    },

    async createPart(payload: CreatePartPayload) {
      this.loading = true;
      try {
        const newPart = await api.createPart(payload);
        this.parts.unshift(newPart);
        this.totalCount++;
        await this.fetchCategories();
        return newPart;
      } finally {
        this.loading = false;
      }
    },

    async updatePart(id: number, payload: UpdatePartPayload) {
      this.loading = true;
      try {
        const updated = await api.updatePart(id, payload);
        const idx = this.parts.findIndex(p => p.id === id);
        if (idx !== -1) {
          this.parts[idx] = updated;
        }
        await this.fetchCategories();
        return updated;
      } finally {
        this.loading = false;
      }
    },

    async deletePart(id: number) {
      this.loading = true;
      try {
        await api.deletePart(id);
        this.parts = this.parts.filter(p => p.id !== id);
        this.totalCount = Math.max(0, this.totalCount - 1);
        await this.fetchCategories();
      } finally {
        this.loading = false;
      }
    }
  }
});
