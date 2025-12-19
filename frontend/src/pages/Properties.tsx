import { useState, useEffect } from 'react';
import { useApp } from '@/contexts/AppContext';
import { api } from '@/lib/api';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { Label } from '@/components/ui/label';
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from '@/components/ui/select';
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from '@/components/ui/card';
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from '@/components/ui/table';
import { useToast } from '@/hooks/use-toast';
import { Loader2, AlertCircle, Home, Building2 } from 'lucide-react';
import { Alert, AlertDescription } from '@/components/ui/alert';

export default function Properties() {
  const { currentClientId, clientProperties, setClientProperties } = useApp();
  const { toast } = useToast();
  const [loading, setLoading] = useState(false);
  const [formData, setFormData] = useState({
    alias: '',
    propertyType: 'Apartment',
    city: '',
    country: 'Perú',
    value: '',
  });

  useEffect(() => {
    if (currentClientId) {
      loadProperties();
    }
  }, [currentClientId]);

  const loadProperties = async () => {
    if (!currentClientId) return;
    try {
      const properties = await api.getClientProperties(currentClientId);
      setClientProperties(properties);
    } catch (error) {
      toast({
        title: 'Error',
        description: 'No se pudieron cargar las propiedades',
        variant: 'destructive',
      });
    }
  };

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!currentClientId) return;

    setLoading(true);

    const payload = {
      alias: formData.alias,
      propertyType: formData.propertyType,
      city: formData.city,
      country: formData.country,
      value: parseFloat(formData.value),
    };

    try {
      await api.createProperty(currentClientId, payload);
      toast({
        title: 'Éxito',
        description: 'Propiedad registrada correctamente',
      });
      setFormData({
        alias: '',
        propertyType: 'Apartment',
        city: '',
        country: 'Perú',
        value: '',
      });
      loadProperties();
    } catch (error) {
      toast({
        title: 'Error',
        description: error instanceof Error ? error.message : 'No se pudo registrar la propiedad',
        variant: 'destructive',
      });
    } finally {
      setLoading(false);
    }
  };

  if (!currentClientId) {
    return (
      <div className="max-w-5xl mx-auto">
        <Alert className="border-amber-200 bg-amber-50 text-amber-900">
          <AlertCircle className="h-4 w-4" />
          <AlertDescription>
            Por favor, cree primero un perfil de cliente antes de registrar propiedades.
          </AlertDescription>
        </Alert>
      </div>
    );
  }

  return (
    <div className="max-w-5xl mx-auto space-y-6">
      <Card className="card-hover border-border/50 shadow-[var(--shadow-card)]">
        <CardHeader className="space-y-1 pb-6">
          <div className="flex items-center gap-3">
            <div className="h-12 w-12 rounded-xl bg-gradient-to-br from-primary to-primary/80 flex items-center justify-center">
              <Building2 className="h-6 w-6 text-primary-foreground" />
            </div>
            <div>
              <CardTitle className="text-2xl">Registrar Propiedad</CardTitle>
              <CardDescription className="text-base">Añada una nueva propiedad para el cliente actual</CardDescription>
            </div>
          </div>
        </CardHeader>
        <CardContent>
          <form onSubmit={handleSubmit} className="space-y-6">
            <div className="grid grid-cols-1 md:grid-cols-2 gap-4">
              <div className="space-y-2">
                <Label htmlFor="alias" className="text-sm font-medium">Nombre de la Propiedad *</Label>
                <Input
                  id="alias"
                  required
                  placeholder="ej. Departamento San Borja"
                  className="h-11"
                  value={formData.alias}
                  onChange={(e) => setFormData({ ...formData, alias: e.target.value })}
                />
              </div>
              <div className="space-y-2">
                <Label htmlFor="propertyType" className="text-sm font-medium">Tipo de Propiedad *</Label>
                <Select
                  value={formData.propertyType}
                  onValueChange={(value) => setFormData({ ...formData, propertyType: value })}
                >
                  <SelectTrigger className="h-11">
                    <SelectValue />
                  </SelectTrigger>
                  <SelectContent>
                    <SelectItem value="Apartment">Departamento</SelectItem>
                    <SelectItem value="House">Casa</SelectItem>
                    <SelectItem value="Land">Terreno</SelectItem>
                    <SelectItem value="Other">Otro</SelectItem>
                  </SelectContent>
                </Select>
              </div>
            </div>

            <div className="grid grid-cols-1 md:grid-cols-2 gap-4">
              <div className="space-y-2">
                <Label htmlFor="city" className="text-sm font-medium">Ciudad *</Label>
                <Input
                  id="city"
                  required
                  placeholder="Lima"
                  className="h-11"
                  value={formData.city}
                  onChange={(e) => setFormData({ ...formData, city: e.target.value })}
                />
              </div>
              <div className="space-y-2">
                <Label htmlFor="country" className="text-sm font-medium">País *</Label>
                <Input
                  id="country"
                  required
                  className="h-11"
                  value={formData.country}
                  onChange={(e) => setFormData({ ...formData, country: e.target.value })}
                />
              </div>
            </div>

            <div className="space-y-2">
              <Label htmlFor="value" className="text-sm font-medium">Valor de la Propiedad (S/) *</Label>
              <Input
                id="value"
                type="number"
                step="0.01"
                required
                placeholder="350000.00"
                className="h-11"
                value={formData.value}
                onChange={(e) => setFormData({ ...formData, value: e.target.value })}
              />
            </div>

            <Button type="submit" className="w-full h-12 text-base font-medium" disabled={loading}>
              {loading && <Loader2 className="mr-2 h-5 w-5 animate-spin" />}
              Registrar Propiedad
            </Button>
          </form>
        </CardContent>
      </Card>

      <Card className="border-border/50 shadow-[var(--shadow-card)]">
        <CardHeader>
          <div className="flex items-center gap-3">
            <Home className="h-5 w-5 text-primary" />
            <div>
              <CardTitle className="text-xl">Propiedades del Cliente</CardTitle>
              <CardDescription>Lista de propiedades registradas</CardDescription>
            </div>
          </div>
        </CardHeader>
        <CardContent>
          {clientProperties.length === 0 ? (
            <p className="text-center text-muted-foreground py-12">No hay propiedades registradas aún</p>
          ) : (
            <div className="rounded-lg border border-border/50 overflow-hidden">
              <Table>
                <TableHeader>
                  <TableRow className="bg-muted/30">
                    <TableHead className="font-semibold">Nombre</TableHead>
                    <TableHead className="font-semibold">Tipo</TableHead>
                    <TableHead className="font-semibold">Ciudad</TableHead>
                    <TableHead className="text-right font-semibold">Valor</TableHead>
                  </TableRow>
                </TableHeader>
                <TableBody>
                  {clientProperties.map((property) => (
                    <TableRow key={property.id} className="hover:bg-muted/20">
                      <TableCell className="font-medium">{property.alias}</TableCell>
                      <TableCell>
                        {property.propertyType === 'Apartment' ? 'Departamento' : 
                         property.propertyType === 'House' ? 'Casa' :
                         property.propertyType === 'Land' ? 'Terreno' : 'Otro'}
                      </TableCell>
                      <TableCell>{property.city}</TableCell>
                      <TableCell className="text-right font-medium">
                        S/ {new Intl.NumberFormat('es-PE', {
                          minimumFractionDigits: 2,
                          maximumFractionDigits: 2,
                        }).format(property.value)}
                      </TableCell>
                    </TableRow>
                  ))}
                </TableBody>
              </Table>
            </div>
          )}
        </CardContent>
      </Card>
    </div>
  );
}
