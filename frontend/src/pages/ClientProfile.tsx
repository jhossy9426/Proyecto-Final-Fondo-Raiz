import { useState, useEffect } from 'react';
import { useApp } from '@/contexts/AppContext';
import { api } from '@/lib/api';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { Label } from '@/components/ui/label';
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from '@/components/ui/select';
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from '@/components/ui/card';
import { useToast } from '@/hooks/use-toast';
import { Loader2, User } from 'lucide-react';

export default function ClientProfile() {
  const { currentClientId, setCurrentClientId, setCurrentClient } = useApp();
  const { toast } = useToast();
  const [loading, setLoading] = useState(false);
  const [formData, setFormData] = useState({
    documentId: '',
    firstName: '',
    lastName: '',
    birthDate: '',
    employmentType: 'Employee',
    monthlyIncome: '',
    monthlyExpenses: '',
    email: '',
    phone: '',
  });
  const [expenseError, setExpenseError] = useState('');
  const [phoneError, setPhoneError] = useState('');

  useEffect(() => {
    if (currentClientId) {
      loadClient(currentClientId);
    }
  }, [currentClientId]);

  const loadClient = async (id: string) => {
    try {
      setLoading(true);
      const client = await api.getClient(id);
      setCurrentClient(client);

      // El backend devuelve fullName; lo separamos en firstName / lastName
      const fullName: string = client.fullName ?? '';
      const parts = fullName.trim().split(' ').filter(Boolean);
      const firstNameFromFull = parts[0] ?? '';
      const lastNameFromFull = parts.slice(1).join(' ');

      const firstName: string = client.firstName ?? firstNameFromFull ?? '';
      const lastName: string = client.lastName ?? lastNameFromFull ?? '';

      // birthDate puede venir como ISO; nos quedamos con yyyy-MM-dd
      const birthDateValue: string =
        client.birthDate
          ? String(client.birthDate).substring(0, 10)
          : '';

      setFormData({
        documentId: client.documentId ?? '',
        firstName,
        lastName,
        birthDate: birthDateValue,
        employmentType: client.employmentType ?? 'Employee',
        monthlyIncome: client.monthlyIncome != null ? String(client.monthlyIncome) : '',
        monthlyExpenses: client.monthlyExpenses != null ? String(client.monthlyExpenses) : '',
        email: client.email ?? '',
        phone: client.phone ?? '',
      });

      // limpiamos errores si venías de un estado inválido
      setExpenseError('');
      setPhoneError('');
    } catch (error) {
      toast({
        title: 'Error',
        description: 'No se pudo cargar los datos del cliente',
        variant: 'destructive',
      });
    } finally {
      setLoading(false);
    }
  };

  const validateExpenses = (income: string, expenses: string) => {
    const incomeNum = parseFloat(income);
    const expensesNum = parseFloat(expenses);
    
    if (expenses && income && expensesNum > incomeNum) {
      setExpenseError('Los gastos fijos no pueden ser mayores al ingreso mensual');
      return false;
    }
    setExpenseError('');
    return true;
  };

  const validatePhone = (phone: string) => {
    if (!phone) {
      setPhoneError('');
      return true;
    }
    if (phone.length !== 9) {
      setPhoneError('El celular debe tener exactamente 9 dígitos');
      return false;
    }
    if (!phone.startsWith('9')) {
      setPhoneError('El celular debe empezar con 9');
      return false;
    }
    setPhoneError('');
    return true;
  };

  const handlePhoneChange = (value: string) => {
    // Solo permitir números y máximo 9 dígitos
    const cleaned = value.replace(/\D/g, '').slice(0, 9);
    setFormData({ ...formData, phone: cleaned });
    validatePhone(cleaned);
  };

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    
    if (!validateExpenses(formData.monthlyIncome, formData.monthlyExpenses)) {
      toast({
        title: 'Error de Validación',
        description: 'Los gastos fijos mensuales no pueden ser mayores al ingreso mensual',
        variant: 'destructive',
      });
      return;
    }

    if (formData.phone && !validatePhone(formData.phone)) {
      toast({
        title: 'Error de Validación',
        description: 'El celular debe tener 9 dígitos y empezar con 9',
        variant: 'destructive',
      });
      return;
    }
    
    setLoading(true);

    const payload = {
      documentId: formData.documentId,
      firstName: formData.firstName,
      lastName: formData.lastName,
      birthDate: formData.birthDate,
      employmentType: formData.employmentType,
      monthlyIncome: parseFloat(formData.monthlyIncome),
      monthlyExpenses: parseFloat(formData.monthlyExpenses),
      email: formData.email || undefined,
      phone: formData.phone || undefined,
    };

    try {
      const client = currentClientId
        ? await api.updateClient(currentClientId, payload)
        : await api.createClient(payload);

      setCurrentClientId(client.id);
      setCurrentClient(client);

      toast({
        title: 'Éxito',
        description: currentClientId ? 'Perfil actualizado correctamente' : 'Perfil creado correctamente',
      });
    } catch (error) {
      toast({
        title: 'Error',
        description: error instanceof Error ? error.message : 'No se pudo guardar el perfil',
        variant: 'destructive',
      });
    } finally {
      setLoading(false);
    }
  };

  return (
    <div className="max-w-4xl mx-auto">
      <Card className="card-hover border-border/40 shadow-[var(--shadow-elegant)] bg-gradient-to-br from-card via-card to-accent/30 backdrop-blur-sm overflow-hidden">
        <div className="absolute inset-0 bg-gradient-to-br from-primary/5 via-transparent to-transparent pointer-events-none" />
        <CardHeader className="space-y-1 pb-8 relative">
          <div className="flex items-center gap-4">
            <div className="h-14 w-14 rounded-2xl bg-gradient-to-br from-primary via-primary to-primary-glow flex items-center justify-center shadow-lg shadow-primary/25">
              <User className="h-7 w-7 text-primary-foreground" />
            </div>
            <div>
              <CardTitle className="text-3xl font-bold">Perfil del Cliente</CardTitle>
              <CardDescription className="text-base mt-1">
                Registre o actualice la información financiera del cliente
              </CardDescription>
            </div>
          </div>
        </CardHeader>
        <CardContent className="relative">
          <form onSubmit={handleSubmit} className="space-y-7">
            <div className="grid grid-cols-1 md:grid-cols-2 gap-5">
              <div className="space-y-2.5">
                <Label htmlFor="documentId" className="text-sm font-semibold text-foreground">
                  DNI / RUC *
                </Label>
                <Input
                  id="documentId"
                  required
                  placeholder="12345678"
                  className="h-12 border-border/60 focus:border-primary focus:ring-2 focus:ring-primary/20 transition-all"
                  value={formData.documentId}
                  onChange={(e) => setFormData({ ...formData, documentId: e.target.value })}
                />
              </div>
              <div className="space-y-2.5">
                <Label htmlFor="birthDate" className="text-sm font-semibold text-foreground">
                  Fecha de Nacimiento *
                </Label>
                <Input
                  id="birthDate"
                  type="date"
                  required
                  className="h-12 border-border/60 focus:border-primary focus:ring-2 focus:ring-primary/20 transition-all"
                  value={formData.birthDate}
                  onChange={(e) => setFormData({ ...formData, birthDate: e.target.value })}
                />
              </div>
            </div>

            <div className="grid grid-cols-1 md:grid-cols-2 gap-5">
              <div className="space-y-2.5">
                <Label htmlFor="firstName" className="text-sm font-semibold text-foreground">
                  Nombres *
                </Label>
                <Input
                  id="firstName"
                  required
                  placeholder="Juan Carlos"
                  className="h-12 border-border/60 focus:border-primary focus:ring-2 focus:ring-primary/20 transition-all"
                  value={formData.firstName}
                  onChange={(e) => setFormData({ ...formData, firstName: e.target.value })}
                />
              </div>
              <div className="space-y-2.5">
                <Label htmlFor="lastName" className="text-sm font-semibold text-foreground">
                  Apellidos *
                </Label>
                <Input
                  id="lastName"
                  required
                  placeholder="Pérez García"
                  className="h-12 border-border/60 focus:border-primary focus:ring-2 focus:ring-primary/20 transition-all"
                  value={formData.lastName}
                  onChange={(e) => setFormData({ ...formData, lastName: e.target.value })}
                />
              </div>
            </div>

            <div className="grid grid-cols-1 md:grid-cols-2 gap-5">
              <div className="space-y-2.5">
                <Label htmlFor="employmentType" className="text-sm font-semibold text-foreground">
                  Tipo de Empleo *
                </Label>
                <Select
                  value={formData.employmentType}
                  onValueChange={(value) => setFormData({ ...formData, employmentType: value })}
                >
                  <SelectTrigger className="h-12 border-border/60 focus:border-primary focus:ring-2 focus:ring-primary/20 transition-all">
                    <SelectValue />
                  </SelectTrigger>
                  <SelectContent>
                    <SelectItem value="Employee">Empleado</SelectItem>
                    <SelectItem value="Self-employed">Independiente</SelectItem>
                    <SelectItem value="Other">Otro</SelectItem>
                  </SelectContent>
                </Select>
              </div>
              <div className="space-y-2.5">
                <Label htmlFor="phone" className="text-sm font-semibold text-foreground">
                  Celular
                </Label>
                <Input
                  id="phone"
                  type="tel"
                  placeholder="987654321"
                  maxLength={9}
                  className={`h-12 border-border/60 focus:border-primary focus:ring-2 focus:ring-primary/20 transition-all ${
                    phoneError ? 'border-destructive focus:border-destructive focus:ring-destructive/20' : ''
                  }`}
                  value={formData.phone}
                  onChange={(e) => handlePhoneChange(e.target.value)}
                />
                {phoneError && (
                  <p className="text-sm text-destructive font-medium mt-1">{phoneError}</p>
                )}
              </div>
            </div>

            <div className="space-y-2.5">
              <Label htmlFor="email" className="text-sm font-semibold text-foreground">
                Correo Electrónico
              </Label>
              <Input
                id="email"
                type="email"
                placeholder="correo@ejemplo.com"
                className="h-12 border-border/60 focus:border-primary focus:ring-2 focus:ring-primary/20 transition-all"
                value={formData.email}
                onChange={(e) => setFormData({ ...formData, email: e.target.value })}
              />
            </div>

            <div className="grid grid-cols-1 md:grid-cols-2 gap-5">
              <div className="space-y-2.5">
                <Label htmlFor="monthlyIncome" className="text-sm font-semibold text-foreground">
                  Ingreso Mensual (S/) *
                </Label>
                <Input
                  id="monthlyIncome"
                  type="number"
                  step="0.01"
                  required
                  placeholder="5000.00"
                  className="h-12 border-border/60 focus:border-primary focus:ring-2 focus:ring-primary/20 transition-all"
                  value={formData.monthlyIncome}
                  onChange={(e) => {
                    setFormData({ ...formData, monthlyIncome: e.target.value });
                    validateExpenses(e.target.value, formData.monthlyExpenses);
                  }}
                />
              </div>
              <div className="space-y-2.5">
                <Label htmlFor="monthlyExpenses" className="text-sm font-semibold text-foreground">
                  Gastos Fijos Mensuales (S/) *
                </Label>
                <Input
                  id="monthlyExpenses"
                  type="number"
                  step="0.01"
                  required
                  placeholder="2000.00"
                  className={`h-12 border-border/60 focus:border-primary focus:ring-2 focus:ring-primary/20 transition-all ${
                    expenseError ? 'border-destructive focus:border-destructive focus:ring-destructive/20' : ''
                  }`}
                  value={formData.monthlyExpenses}
                  onChange={(e) => {
                    setFormData({ ...formData, monthlyExpenses: e.target.value });
                    validateExpenses(formData.monthlyIncome, e.target.value);
                  }}
                />
                {expenseError && (
                  <p className="text-sm text-destructive font-medium mt-1">{expenseError}</p>
                )}
              </div>
            </div>

            <Button
              type="submit"
              className="w-full h-14 text-base font-semibold shadow-lg shadow-primary/25 hover:shadow-xl hover:shadow-primary/30 transition-all"
              disabled={loading}
            >
              {loading && <Loader2 className="mr-2 h-5 w-5 animate-spin" />}
              {currentClientId ? 'Actualizar Perfil' : 'Guardar Perfil'}
            </Button>
          </form>
        </CardContent>
      </Card>
    </div>
  );
}
