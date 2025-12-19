import { useMemo, useState } from 'react';
import { useNavigate } from 'react-router-dom';
import { useApp } from '@/contexts/AppContext';
import { api } from '@/lib/api';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { Label } from '@/components/ui/label';
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from '@/components/ui/select';
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from '@/components/ui/card';
import { useToast } from '@/hooks/use-toast';
import { Loader2, AlertCircle, FileText } from 'lucide-react';
import { Alert, AlertDescription } from '@/components/ui/alert';

export default function NewQuote() {
  const { currentClientId, clientProperties } = useApp();
  const { toast } = useToast();
  const navigate = useNavigate();

  const [loading, setLoading] = useState(false);
  const [errorDownPayment, setErrorDownPayment] = useState<string>('');

  const [formData, setFormData] = useState({
    propertyId: '',
    downPaymentPercent: '20', // mínimo por defecto
    termYears: '',
    currency: 'PEN',
    rateType: 'FIXED',
  });

  const selectedProperty = useMemo(() => {
    return clientProperties.find(p => p.id === formData.propertyId) || null;
  }, [clientProperties, formData.propertyId]);

  const propertyValue = selectedProperty?.value ?? 0;

  const downPaymentPercentNum = useMemo(() => {
    const v = parseFloat(formData.downPaymentPercent);
    return Number.isFinite(v) ? v : 0;
  }, [formData.downPaymentPercent]);

  const downPaymentAmount = useMemo(() => {
    if (!propertyValue) return 0;
    return (propertyValue * downPaymentPercentNum) / 100;
  }, [propertyValue, downPaymentPercentNum]);

  const loanAmount = useMemo(() => {
    if (!propertyValue) return 0;
    return Math.max(propertyValue - downPaymentAmount, 0);
  }, [propertyValue, downPaymentAmount]);

  const validateDownPayment = (valueStr: string) => {
    const v = parseFloat(valueStr);

    if (!Number.isFinite(v)) {
      setErrorDownPayment('Ingrese un porcentaje válido');
      return false;
    }
    if (v < 20) {
      setErrorDownPayment('La inicial mínima es 20%');
      return false;
    }
    if (v > 90) {
      setErrorDownPayment('La inicial no puede ser mayor a 90%');
      return false;
    }

    setErrorDownPayment('');
    return true;
  };

  const formatMoney = (amount: number) =>
    `S/ ${new Intl.NumberFormat('es-PE', { minimumFractionDigits: 2, maximumFractionDigits: 2 }).format(amount)}`;

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!currentClientId) return;

    if (!formData.propertyId) {
      toast({ title: 'Error', description: 'Seleccione una propiedad', variant: 'destructive' });
      return;
    }

    const okDown = validateDownPayment(formData.downPaymentPercent);
    if (!okDown) {
      toast({ title: 'Error', description: 'Revise la inicial (%)', variant: 'destructive' });
      return;
    }

    const term = parseInt(formData.termYears);
    if (!Number.isFinite(term) || term < 1 || term > 30) {
      toast({ title: 'Error', description: 'El plazo debe ser entre 1 y 30 años', variant: 'destructive' });
      return;
    }

    if (!propertyValue || propertyValue <= 0) {
      toast({ title: 'Error', description: 'La propiedad seleccionada no tiene valor válido', variant: 'destructive' });
      return;
    }

    setLoading(true);

    const payload = {
      clientId: currentClientId,
      propertyId: formData.propertyId,

      downPaymentPercent: downPaymentPercentNum,
      propertyValue: propertyValue,

      termYears: term,
      currency: formData.currency,
      rateType: formData.rateType,
    };

    try {
      const quote = await api.createQuote(payload as any);
      toast({ title: 'Éxito', description: 'Solicitud de cotización creada correctamente' });
      navigate(`/quotes/${quote.id}`);
    } catch (error) {
      toast({
        title: 'Error',
        description: error instanceof Error ? error.message : 'No se pudo crear la cotización',
        variant: 'destructive',
      });
    } finally {
      setLoading(false);
    }
  };

  if (!currentClientId) {
    return (
      <div className="max-w-3xl mx-auto">
        <Alert className="border-amber-200 bg-amber-50 text-amber-900">
          <AlertCircle className="h-4 w-4" />
          <AlertDescription>
            Por favor, cree primero un perfil de cliente antes de solicitar una cotización.
          </AlertDescription>
        </Alert>
      </div>
    );
  }

  if (clientProperties.length === 0) {
    return (
      <div className="max-w-3xl mx-auto">
        <Alert className="border-amber-200 bg-amber-50 text-amber-900">
          <AlertCircle className="h-4 w-4" />
          <AlertDescription>
            Por favor, registre al menos una propiedad antes de solicitar una cotización.
          </AlertDescription>
        </Alert>
      </div>
    );
  }

  return (
    <div className="max-w-3xl mx-auto">
      <Card className="card-hover border-border/50 shadow-[var(--shadow-card)]">
        <CardHeader className="space-y-1 pb-6">
          <div className="flex items-center gap-3">
            <div className="h-12 w-12 rounded-xl bg-gradient-to-br from-primary to-primary/80 flex items-center justify-center">
              <FileText className="h-6 w-6 text-primary-foreground" />
            </div>
            <div>
              <CardTitle className="text-2xl">Solicitar Cotización</CardTitle>
              <CardDescription className="text-base">
                Ingrese la inicial (%) y el sistema calculará el monto del préstamo automáticamente
              </CardDescription>
            </div>
          </div>
        </CardHeader>

        <CardContent>
          <form onSubmit={handleSubmit} className="space-y-6">
            {/* Propiedad */}
            <div className="space-y-2">
              <Label htmlFor="propertyId" className="text-sm font-medium">Seleccionar Propiedad *</Label>
              <Select
                value={formData.propertyId}
                onValueChange={(value) => setFormData({ ...formData, propertyId: value })}
                required
              >
                <SelectTrigger className="h-11">
                  <SelectValue placeholder="Elija una propiedad" />
                </SelectTrigger>
                <SelectContent>
                  {clientProperties.map((property) => (
                    <SelectItem key={property.id} value={property.id}>
                      {property.alias} - {property.city} ({formatMoney(property.value)})
                    </SelectItem>
                  ))}
                </SelectContent>
              </Select>
            </div>

            {/* Inicial % y plazo */}
            <div className="grid grid-cols-1 md:grid-cols-2 gap-4">
              <div className="space-y-2">
                <Label htmlFor="downPaymentPercent" className="text-sm font-medium">Inicial (%) * (mín. 20%)</Label>
                <Input
                  id="downPaymentPercent"
                  type="number"
                  step="0.01"
                  min="20"
                  max="90"
                  required
                  placeholder="20"
                  className={`h-11 ${errorDownPayment ? 'border-destructive' : ''}`}
                  value={formData.downPaymentPercent}
                  onChange={(e) => {
                    const v = e.target.value;
                    setFormData({ ...formData, downPaymentPercent: v });
                    validateDownPayment(v);
                  }}
                />
                {errorDownPayment && (
                  <p className="text-sm text-destructive font-medium">{errorDownPayment}</p>
                )}
              </div>

              <div className="space-y-2">
                <Label htmlFor="termYears" className="text-sm font-medium">Plazo (Años) *</Label>
                <Input
                  id="termYears"
                  type="number"
                  min="1"
                  max="30"
                  required
                  placeholder="20"
                  className="h-11"
                  value={formData.termYears}
                  onChange={(e) => setFormData({ ...formData, termYears: e.target.value })}
                />
              </div>
            </div>

            {/* Montos calculados */}
            <div className="grid grid-cols-1 md:grid-cols-2 gap-4">
              <div className="space-y-2">
                <Label className="text-sm font-medium">Inicial (S/)</Label>
                <Input
                  readOnly
                  className="h-11 bg-muted/30"
                  value={propertyValue ? formatMoney(downPaymentAmount) : 'Seleccione una propiedad'}
                />
              </div>

              <div className="space-y-2">
                <Label className="text-sm font-medium">Monto del Préstamo (autocalculado) (S/)</Label>
                <Input
                  readOnly
                  className="h-11 bg-muted/30"
                  value={propertyValue ? formatMoney(loanAmount) : 'Seleccione una propiedad'}
                />
              </div>
            </div>

            {/* Moneda y tasa */}
            <div className="grid grid-cols-1 md:grid-cols-2 gap-4">
              <div className="space-y-2">
                <Label htmlFor="currency" className="text-sm font-medium">Moneda *</Label>
                <Select
                  value={formData.currency}
                  onValueChange={(value) => setFormData({ ...formData, currency: value })}
                >
                  <SelectTrigger className="h-11">
                    <SelectValue />
                  </SelectTrigger>
                  <SelectContent>
                    <SelectItem value="PEN">PEN (Soles)</SelectItem>
                    <SelectItem value="USD">USD (Dólares)</SelectItem>
                  </SelectContent>
                </Select>
              </div>

              <div className="space-y-2">
                <Label htmlFor="rateType" className="text-sm font-medium">Tipo de Tasa *</Label>
                <Select
                  value={formData.rateType}
                  onValueChange={(value) => setFormData({ ...formData, rateType: value })}
                >
                  <SelectTrigger className="h-11">
                    <SelectValue />
                  </SelectTrigger>
                  <SelectContent>
                    <SelectItem value="FIXED">Fija</SelectItem>
                    <SelectItem value="VARIABLE">Variable</SelectItem>
                  </SelectContent>
                </Select>
              </div>
            </div>

            <Button
              type="submit"
              className="w-full h-12 text-base font-medium"
              disabled={loading || !!errorDownPayment || !formData.propertyId}
            >
              {loading && <Loader2 className="mr-2 h-5 w-5 animate-spin" />}
              Solicitar Cotización
            </Button>
          </form>
        </CardContent>
      </Card>
    </div>
  );
}
