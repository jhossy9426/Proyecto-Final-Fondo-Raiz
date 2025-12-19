import { useEffect, useState } from 'react';
import { useParams } from 'react-router-dom';
import { api } from '@/lib/api';
import { Quote } from '@/types';
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from '@/components/ui/card';
import { Badge } from '@/components/ui/badge';
import { Separator } from '@/components/ui/separator';
import { useToast } from '@/hooks/use-toast';
import { Button } from '@/components/ui/button';
import { Loader2, TrendingUp, Calendar, DollarSign, Home, User, Mail } from 'lucide-react';

export default function QuoteDetail() {
  const { id } = useParams<{ id: string }>();
  const { toast } = useToast();

  const [quote, setQuote] = useState<Quote | null>(null);
  const [loading, setLoading] = useState(true);
  const [sendingEmail, setSendingEmail] = useState(false);

  useEffect(() => {
    if (id) loadQuote(id);
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [id]);

  const loadQuote = async (quoteId: string) => {
    setLoading(true);
    try {
      const data = await api.getQuote(quoteId);
      setQuote(data);
    } catch {
      toast({
        title: 'Error',
        description: 'No se pudieron cargar los detalles de la cotización',
        variant: 'destructive',
      });
      setQuote(null);
    } finally {
      setLoading(false);
    }
  };

  const getStatusColor = (status: string) => {
    const colors: Record<string, string> = {
      REQUESTED: 'bg-secondary',
      RISK_EVALUATED: 'bg-blue-500',
      PRICED: 'bg-yellow-500',
      COMPLETED: 'bg-green-500',
      REJECTED: 'bg-destructive',
    };
    return colors[status] || 'bg-secondary';
  };

  const getStatusText = (status: string) => {
    const texts: Record<string, string> = {
      REQUESTED: 'Solicitado',
      RISK_EVALUATED: 'Riesgo Evaluado',
      PRICED: 'Precio Calculado',
      COMPLETED: 'Completado',
      REJECTED: 'Rechazado',
    };
    return texts[status] || status;
  };

  const getRiskColor = (segment?: string) => {
    if (!segment) return 'bg-secondary';
    const colors: Record<string, string> = {
      LOW: 'bg-green-500',
      MEDIUM: 'bg-yellow-500',
      HIGH: 'bg-destructive',
    };
    return colors[segment] || 'bg-secondary';
  };

  const getRiskText = (segment?: string) => {
    if (!segment) return 'N/A';
    const texts: Record<string, string> = {
      LOW: 'Bajo',
      MEDIUM: 'Medio',
      HIGH: 'Alto',
    };
    return texts[segment] || segment;
  };

  const formatCurrency = (amount: number) => {
    return `S/ ${new Intl.NumberFormat('es-PE', {
      minimumFractionDigits: 2,
      maximumFractionDigits: 2,
    }).format(amount)}`;
  };

  // ✅ FIX: usa fullName si viene, si no arma first+last
  const getClientDisplayName = () => {
    const c = quote?.client;
    if (!c) return 'N/A';

    const fullNameFromApi = (c as any).fullName as string | undefined;
    if (fullNameFromApi && fullNameFromApi.trim().length > 0) return fullNameFromApi.trim();

    const full = `${c.firstName ?? ''} ${c.lastName ?? ''}`.trim();
    return full.length > 0 ? full : 'N/A';
  };

  const handleSendEmail = async () => {
    if (!quote) return;

    // Solo si COMPLETED (por UI y por seguridad)
    if (quote.status !== 'COMPLETED') {
      toast({
        title: 'No permitido',
        description: 'Solo se puede enviar por correo cuando la cotización está COMPLETED.',
        variant: 'destructive',
      });
      return;
    }

    const toEmail = quote.client?.email;
    if (!toEmail) {
      toast({
        title: 'Falta correo',
        description: 'El cliente no tiene correo registrado en su perfil.',
        variant: 'destructive',
      });
      return;
    }

    try {
      setSendingEmail(true);

      // ✅ OPCIÓN A: solo enviamos { toEmail } (Gateway arma el quote para el PDF)
      await api.sendQuoteByEmail(quote.id, { toEmail });

      toast({
        title: 'Correo enviado',
        description: `Se envió el PDF a ${toEmail}`,
      });
    } catch (e) {
      toast({
        title: 'Error',
        description: e instanceof Error ? e.message : 'No se pudo enviar el correo',
        variant: 'destructive',
      });
    } finally {
      setSendingEmail(false);
    }
  };

  if (loading) {
    return (
      <div className="flex justify-center items-center min-h-[400px]">
        <Loader2 className="h-8 w-8 animate-spin text-primary" />
      </div>
    );
  }

  if (!quote) {
    return (
      <div className="text-center py-12">
        <p className="text-muted-foreground">Cotización no encontrada</p>
      </div>
    );
  }

  return (
    <div className="max-w-6xl mx-auto space-y-6">
      {/* Header */}
      <div className="flex items-center justify-between gap-3 flex-wrap">
        <div>
          <h1 className="text-3xl font-bold bg-gradient-to-r from-foreground to-foreground/70 bg-clip-text text-transparent">
            Detalles de Cotización
          </h1>
          <p className="text-muted-foreground mt-1">ID: {quote.id.substring(0, 8)}...</p>
        </div>

        <div className="flex items-center gap-3">
          <Badge className={`${getStatusColor(quote.status)} text-white px-4 py-2 text-sm`}>
            {getStatusText(quote.status)}
          </Badge>

          {/* ✅ Botón SOLO si COMPLETED */}
          {quote.status === 'COMPLETED' && (
            <Button onClick={handleSendEmail} disabled={sendingEmail} className="h-10">
              {sendingEmail ? (
                <>
                  <Loader2 className="mr-2 h-4 w-4 animate-spin" /> Enviando...
                </>
              ) : (
                <>
                  <Mail className="mr-2 h-4 w-4" /> Enviar por correo
                </>
              )}
            </Button>
          )}
        </div>
      </div>

      {/* Cliente + Propiedad */}
      <div className="grid grid-cols-1 md:grid-cols-2 gap-6">
        <Card className="card-hover border-border/50 shadow-[var(--shadow-card)]">
          <CardHeader>
            <CardTitle className="flex items-center gap-2">
              <User className="h-5 w-5 text-primary" />
              Información del Cliente
            </CardTitle>
          </CardHeader>
          <CardContent className="space-y-3">
            <div>
              <p className="text-sm text-muted-foreground">Nombre</p>
              <p className="font-medium text-lg">{getClientDisplayName()}</p>
            </div>
            <div>
              <p className="text-sm text-muted-foreground">Documento</p>
              <p className="font-medium">{quote.client?.documentId || 'N/A'}</p>
            </div>
            <div>
              <p className="text-sm text-muted-foreground">Ingreso Mensual</p>
              <p className="font-medium">
                {quote.client?.monthlyIncome != null ? formatCurrency(quote.client.monthlyIncome) : 'N/A'}
              </p>
            </div>
            <div>
              <p className="text-sm text-muted-foreground">Correo</p>
              <p className="font-medium">{quote.client?.email || 'N/A'}</p>
            </div>
          </CardContent>
        </Card>

        <Card className="card-hover border-border/50 shadow-[var(--shadow-card)]">
          <CardHeader>
            <CardTitle className="flex items-center gap-2">
              <Home className="h-5 w-5 text-primary" />
              Información de la Propiedad
            </CardTitle>
          </CardHeader>
          <CardContent className="space-y-3">
            <div>
              <p className="text-sm text-muted-foreground">Propiedad</p>
              <p className="font-medium text-lg">{quote.property?.alias || 'N/A'}</p>
            </div>
            <div>
              <p className="text-sm text-muted-foreground">Ubicación</p>
              <p className="font-medium">
                {quote.property?.city || 'N/A'}, {quote.property?.country || 'N/A'}
              </p>
            </div>
            <div>
              <p className="text-sm text-muted-foreground">Valor de la Propiedad</p>
              <p className="font-medium">
                {quote.property?.value != null ? formatCurrency(quote.property.value) : 'N/A'}
              </p>
            </div>
            <div>
              <p className="text-sm text-muted-foreground">LTV</p>
              <p className="font-medium">{quote.ltv != null ? `${quote.ltv.toFixed(2)}%` : 'N/A'}</p>
            </div>
          </CardContent>
        </Card>
      </div>

      {/* Detalles del Préstamo */}
      <Card className="border-border/50 shadow-[var(--shadow-card)]">
        <CardHeader>
          <CardTitle className="flex items-center gap-2">
            <DollarSign className="h-5 w-5 text-primary" />
            Detalles del Préstamo
          </CardTitle>
        </CardHeader>
        <CardContent>
          <div className="grid grid-cols-2 md:grid-cols-5 gap-6">
            <div>
              <p className="text-sm text-muted-foreground mb-1">Monto Solicitado</p>
              <p className="text-2xl font-bold text-primary">{formatCurrency(quote.amount)}</p>
            </div>
            <div>
              <p className="text-sm text-muted-foreground mb-1">Plazo</p>
              <p className="text-2xl font-bold">{quote.termYears} años</p>
            </div>
            <div>
              <p className="text-sm text-muted-foreground mb-1">Moneda</p>
              <p className="text-2xl font-bold">{quote.currency}</p>
            </div>
            <div>
              <p className="text-sm text-muted-foreground mb-1">Tipo de Tasa</p>
              <p className="text-2xl font-bold">{quote.rateType === 'FIXED' ? 'Fija' : 'Variable'}</p>
            </div>
            <div>
              <p className="text-sm text-muted-foreground mb-1">LTV</p>
              <p className="text-2xl font-bold">{quote.ltv != null ? `${quote.ltv.toFixed(2)}%` : 'N/A'}</p>
              <p className="text-xs text-muted-foreground">(Monto / Valor de la Propiedad)</p>
            </div>
          </div>
        </CardContent>
      </Card>

      {/* Resultados + Riesgo */}
      {quote.interestRate != null && (
        <Card className="border-border/50 shadow-[var(--shadow-card)] bg-gradient-to-br from-card to-muted/20">
          <CardHeader>
            <CardTitle className="flex items-center gap-2">
              <TrendingUp className="h-5 w-5 text-primary" />
              Resultados de la Cotización
            </CardTitle>
            <CardDescription>Oferta automática generada</CardDescription>
          </CardHeader>
          <CardContent>
            <div className="grid grid-cols-1 md:grid-cols-3 gap-8 mb-6">
              <div className="text-center p-4 rounded-xl bg-card border border-border/50">
                <p className="text-sm text-muted-foreground mb-2">Tasa de Interés</p>
                <p className="text-4xl font-bold text-primary">{quote.interestRate.toFixed(2)}%</p>
              </div>
              <div className="text-center p-4 rounded-xl bg-card border border-border/50">
                <p className="text-sm text-muted-foreground mb-2">TCEA</p>
                <p className="text-4xl font-bold text-primary">{quote.tcea?.toFixed(2) ?? 'N/A'}%</p>
              </div>
              <div className="text-center p-4 rounded-xl bg-card border border-border/50">
                <p className="text-sm text-muted-foreground mb-2">Cuota Mensual</p>
                <p className="text-4xl font-bold text-primary">
                  {quote.monthlyPayment != null ? formatCurrency(quote.monthlyPayment) : 'N/A'}
                </p>
              </div>
            </div>

            <Separator className="my-6" />

            <div className="grid grid-cols-2 gap-6">
              <div>
                <p className="text-sm text-muted-foreground mb-2">Puntaje de Riesgo</p>
                <p className="text-2xl font-bold">{quote.riskScore?.toFixed(2) || 'N/A'}</p>
              </div>
              <div>
                <p className="text-sm text-muted-foreground mb-2">Segmento de Riesgo</p>
                <Badge className={`${getRiskColor(quote.riskSegment)} text-white px-4 py-2 text-base`}>
                  {getRiskText(quote.riskSegment)}
                </Badge>
              </div>
            </div>
          </CardContent>
        </Card>
      )}

      {/* Línea de tiempo */}
      {quote.events && quote.events.length > 0 && (
        <Card className="border-border/50 shadow-[var(--shadow-card)]">
          <CardHeader>
            <CardTitle className="flex items-center gap-2">
              <Calendar className="h-5 w-5 text-primary" />
              Línea de Tiempo
            </CardTitle>
            <CardDescription>Eventos internos de procesamiento</CardDescription>
          </CardHeader>
          <CardContent>
            <div className="space-y-4">
              {quote.events.map((event, index) => (
                <div key={event.id} className="flex items-start gap-4">
                  <div className="flex flex-col items-center">
                    <div className="h-4 w-4 rounded-full bg-primary shadow-lg" />
                    {index < quote.events!.length - 1 && <div className="w-0.5 h-10 bg-border mt-2" />}
                  </div>
                  <div className="flex-1 pb-2">
                    <p className="font-semibold text-foreground">{event.eventType}</p>
                    <p className="text-sm text-muted-foreground">
                      {new Date(event.timestamp).toLocaleString('es-PE')}
                    </p>
                  </div>
                </div>
              ))}
            </div>
          </CardContent>
        </Card>
      )}
    </div>
  );
}
