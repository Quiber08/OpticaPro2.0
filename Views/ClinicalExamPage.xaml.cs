using OpticaPro.Models;
using OpticaPro.Services;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;

namespace OpticaProWPF.Views
{
    public partial class ClinicalExamPage : Window
    {
        private Patient _currentPatient;
        private ClinicalExam _examToEdit;

        public ClinicalExamPage(Patient patient, ClinicalExam examToEdit = null)
        {
            InitializeComponent();
            _currentPatient = patient;
            _examToEdit = examToEdit;

            InitializeForm();
        }

        private void InitializeForm()
        {
            if (_currentPatient != null)
            {
                PatientNameTitle.Text = $"PACIENTE: {_currentPatient.FullName}";
            }

            DpExamDate.SelectedDate = DateTime.Now;

            if (_examToEdit != null)
            {
                LoadExistingData();
                BtnDeleteExam.Visibility = Visibility.Visible;
            }
        }

        private void LoadExistingData()
        {
            if (!string.IsNullOrEmpty(_examToEdit.Date))
            {
                if (DateTime.TryParse(_examToEdit.Date, out DateTime savedDate))
                {
                    DpExamDate.SelectedDate = savedDate;
                }
            }

            TxtMotivo.Text = _examToEdit.MotivoConsulta ?? "";
            TxtHistoriaActual.Text = _examToEdit.HistoriaEnfermedad ?? "";
            TxtMedication.Text = _examToEdit.MedicacionActual ?? "";

            TxtLensoSphOD.Text = _examToEdit.LensoSphOD; TxtLensoCylOD.Text = _examToEdit.LensoCylOD; TxtLensoAxisOD.Text = _examToEdit.LensoAxisOD; TxtLensoAddOD.Text = _examToEdit.LensoAddOD;
            TxtLensoSphOI.Text = _examToEdit.LensoSphOI; TxtLensoCylOI.Text = _examToEdit.LensoCylOI; TxtLensoAxisOI.Text = _examToEdit.LensoAxisOI; TxtLensoAddOI.Text = _examToEdit.LensoAddOI;
            TxtTipoLenteUso.Text = _examToEdit.LensoTipoLente;

            CheckFromString(_examToEdit.AntecedentesSistemicos, ChkDiabetes, ChkHipertension, ChkColesterol, ChkTiroides, ChkAlergias);
            CheckFromString(_examToEdit.AntecedentesOculares, ChkGlaucomaFam, ChkCatarataFam, ChkCirugiaRef, ChkTrauma, ChkEstrabismoFam);

            TxtSphereOD.Text = _examToEdit.SphereOD; TxtCylOD.Text = _examToEdit.CylOD; TxtAxisOD.Text = _examToEdit.AxisOD; TxtAddOD.Text = _examToEdit.AddOD;
            TxtSphereOI.Text = _examToEdit.SphereOI; TxtCylOI.Text = _examToEdit.CylOI; TxtAxisOI.Text = _examToEdit.AxisOI; TxtAddOI.Text = _examToEdit.AddOI;

            TxtAvOD.Text = string.IsNullOrEmpty(_examToEdit.AvOD) ? "20/" : _examToEdit.AvOD;
            TxtAvOI.Text = string.IsNullOrEmpty(_examToEdit.AvOI) ? "20/" : _examToEdit.AvOI;
            TxtAvscOD.Text = string.IsNullOrEmpty(_examToEdit.AvscOD) ? "20/" : _examToEdit.AvscOD;
            TxtAvscOI.Text = string.IsNullOrEmpty(_examToEdit.AvscOI) ? "20/" : _examToEdit.AvscOI;

            TxtK1OD.Text = _examToEdit.K1OD; TxtK2OD.Text = _examToEdit.K2OD; TxtKAxisOD.Text = _examToEdit.KAxisOD;
            TxtK1OI.Text = _examToEdit.K1OI; TxtK2OI.Text = _examToEdit.K2OI; TxtKAxisOI.Text = _examToEdit.KAxisOI;

            if (double.TryParse(_examToEdit.Dip, NumberStyles.Any, CultureInfo.InvariantCulture, out double dp) && !double.IsNaN(dp))
            {
                NbDP.Text = dp.ToString();
            }
            else
            {
                NbDP.Text = "";
            }

            if (_examToEdit.ParpadosOD == "Alterado") RbParpadosOD_Alterado.IsChecked = true; else RbParpadosOD_Normal.IsChecked = true;
            if (_examToEdit.ParpadosOI == "Alterado") RbParpadosOI_Alterado.IsChecked = true; else RbParpadosOI_Normal.IsChecked = true;

            if (_examToEdit.PterigionOD == "Presente") RbPterigionOD_Presente.IsChecked = true; else RbPterigionOD_Ninguna.IsChecked = true;
            if (_examToEdit.PterigionOI == "Presente") RbPterigionOI_Presente.IsChecked = true; else RbPterigionOI_Ninguna.IsChecked = true;

            if (_examToEdit.CorneaOD == "Opacidad") RbCorneaOD_Opacidad.IsChecked = true; else RbCorneaOD_Transparente.IsChecked = true;
            if (_examToEdit.CorneaOI == "Opacidad") RbCorneaOI_Opacidad.IsChecked = true; else RbCorneaOI_Transparente.IsChecked = true;

            if (_examToEdit.CatarataOD == "Presente") RbCatarataOD_Presente.IsChecked = true; else RbCatarataOD_Ninguna.IsChecked = true;
            if (_examToEdit.CatarataOI == "Presente") RbCatarataOI_Presente.IsChecked = true; else RbCatarataOI_Ninguna.IsChecked = true;

            if (_examToEdit.GlaucomaOD == "Sospecha") RbGlaucomaOD_Sospecha.IsChecked = true; else RbGlaucomaOD_Normal.IsChecked = true;
            if (_examToEdit.GlaucomaOI == "Sospecha") RbGlaucomaOI_Sospecha.IsChecked = true; else RbGlaucomaOI_Normal.IsChecked = true;

            TxtFondoExcavacion.Text = _examToEdit.FondoExcavacion ?? "";
            TxtFondoMacula.Text = _examToEdit.FondoMacula ?? "";
            TxtFondoRetina.Text = _examToEdit.FondoRetina ?? "";

            if (_examToEdit.MotilidadVersiones == "Alterado") RbMotilidad_Alterado.IsChecked = true; else RbMotilidad_Normal.IsChecked = true;
            TxtCTLejos.Text = _examToEdit.CoverTestLejos ?? "";
            TxtCTCerca.Text = _examToEdit.CoverTestCerca ?? "";
            TxtPPC.Text = _examToEdit.PPC ?? "";
            TxtMotilidadObs.Text = _examToEdit.MotilidadObs ?? "";

            TxtRetinoscopy.Text = _examToEdit.Retinoscopy ?? "";
            TxtOphthalmoscopy.Text = _examToEdit.Ophthalmoscopy ?? "";

            TxtWorthTest.Text = _examToEdit.WorthTest ?? "";
            TxtHirschberg.Text = _examToEdit.Hirschberg ?? "";
            TxtIshihara.Text = _examToEdit.Ishihara ?? "";
            TxtTitmusFly.Text = _examToEdit.TitmusFly ?? "";
            TxtAmsler.Text = _examToEdit.Amsler ?? "";
            TxtArp.Text = _examToEdit.Arp ?? "";
            TxtArn.Text = _examToEdit.Arn ?? "";

            CheckFromString(_examToEdit.DiagnosticoResumen, ChkMiopia, ChkHipermetropia, ChkAstigmatismo, ChkPresbicia, ChkEmetropia);
            CheckFromString(_examToEdit.PatologiaBinocular, ChkAmbliopia, ChkEstrabismo, ChkConjuntivitis, ChkBlefaritis, ChkOjoSeco, ChkQueratocono);

            TxtObs.Text = _examToEdit.Observaciones ?? "";

            SetComboValue(CmbDiseno, _examToEdit.SugerenciaDiseno);
            SetComboValue(CmbMaterial, _examToEdit.SugerenciaMaterial);
        }

        private void SaveExam_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var exam = _examToEdit ?? new ClinicalExam();
                exam.PatientId = _currentPatient.Id;

                if (DpExamDate.SelectedDate.HasValue)
                {
                    exam.Date = DpExamDate.SelectedDate.Value.ToString("dd/MM/yyyy");
                }
                else
                {
                    exam.Date = DateTime.Now.ToString("dd/MM/yyyy");
                }

                exam.MotivoConsulta = TxtMotivo.Text;
                exam.HistoriaEnfermedad = TxtHistoriaActual.Text;
                exam.MedicacionActual = TxtMedication.Text;

                exam.LensoSphOD = TxtLensoSphOD.Text; exam.LensoCylOD = TxtLensoCylOD.Text; exam.LensoAxisOD = TxtLensoAxisOD.Text; exam.LensoAddOD = TxtLensoAddOD.Text;
                exam.LensoSphOI = TxtLensoSphOI.Text; exam.LensoCylOI = TxtLensoCylOI.Text; exam.LensoAxisOI = TxtLensoAxisOI.Text; exam.LensoAddOI = TxtLensoAddOI.Text;
                exam.LensoTipoLente = TxtTipoLenteUso.Text;

                exam.AntecedentesSistemicos = GetCheckedString(ChkDiabetes, ChkHipertension, ChkColesterol, ChkTiroides, ChkAlergias);
                exam.AntecedentesOculares = GetCheckedString(ChkGlaucomaFam, ChkCatarataFam, ChkCirugiaRef, ChkTrauma, ChkEstrabismoFam);

                exam.SphereOD = TxtSphereOD.Text; exam.CylOD = TxtCylOD.Text; exam.AxisOD = TxtAxisOD.Text; exam.AddOD = TxtAddOD.Text;
                exam.SphereOI = TxtSphereOI.Text; exam.CylOI = TxtCylOI.Text; exam.AxisOI = TxtAxisOI.Text; exam.AddOI = TxtAddOI.Text;
                exam.AvOD = TxtAvOD.Text; exam.AvOI = TxtAvOI.Text;
                exam.AvscOD = TxtAvscOD.Text; exam.AvscOI = TxtAvscOI.Text;
                exam.K1OD = TxtK1OD.Text; exam.K2OD = TxtK2OD.Text; exam.KAxisOD = TxtKAxisOD.Text;
                exam.K1OI = TxtK1OI.Text; exam.K2OI = TxtK2OI.Text; exam.KAxisOI = TxtKAxisOI.Text;

                exam.Dip = NbDP.Text;

                exam.ParpadosOD = RbParpadosOD_Alterado.IsChecked == true ? "Alterado" : "Normal";
                exam.ParpadosOI = RbParpadosOI_Alterado.IsChecked == true ? "Alterado" : "Normal";

                exam.PterigionOD = RbPterigionOD_Presente.IsChecked == true ? "Presente" : "Ninguna";
                exam.PterigionOI = RbPterigionOI_Presente.IsChecked == true ? "Presente" : "Ninguna";

                exam.CorneaOD = RbCorneaOD_Opacidad.IsChecked == true ? "Opacidad" : "Transparente";
                exam.CorneaOI = RbCorneaOI_Opacidad.IsChecked == true ? "Opacidad" : "Transparente";

                exam.CatarataOD = RbCatarataOD_Presente.IsChecked == true ? "Presente" : "Ninguna";
                exam.CatarataOI = RbCatarataOI_Presente.IsChecked == true ? "Presente" : "Ninguna";

                exam.GlaucomaOD = RbGlaucomaOD_Sospecha.IsChecked == true ? "Sospecha" : "Normal";
                exam.GlaucomaOI = RbGlaucomaOI_Sospecha.IsChecked == true ? "Sospecha" : "Normal";

                exam.FondoExcavacion = TxtFondoExcavacion.Text;
                exam.FondoMacula = TxtFondoMacula.Text;
                exam.FondoRetina = TxtFondoRetina.Text;

                exam.MotilidadVersiones = RbMotilidad_Alterado.IsChecked == true ? "Alterado" : "Normal";
                exam.CoverTestLejos = TxtCTLejos.Text;
                exam.CoverTestCerca = TxtCTCerca.Text;
                exam.PPC = TxtPPC.Text;
                exam.MotilidadObs = TxtMotilidadObs.Text;

                exam.Retinoscopy = TxtRetinoscopy.Text;
                exam.Ophthalmoscopy = TxtOphthalmoscopy.Text;

                exam.WorthTest = TxtWorthTest.Text;
                exam.Hirschberg = TxtHirschberg.Text;
                exam.Ishihara = TxtIshihara.Text;
                exam.TitmusFly = TxtTitmusFly.Text;
                exam.Amsler = TxtAmsler.Text;
                exam.Arp = TxtArp.Text;
                exam.Arn = TxtArn.Text;

                exam.DiagnosticoResumen = GetCheckedString(ChkMiopia, ChkHipermetropia, ChkAstigmatismo, ChkPresbicia, ChkEmetropia);
                exam.PatologiaBinocular = GetCheckedString(ChkAmbliopia, ChkEstrabismo, ChkConjuntivitis, ChkBlefaritis, ChkOjoSeco, ChkQueratocono);
                exam.Observaciones = TxtObs.Text;

                exam.SugerenciaDiseno = (CmbDiseno.SelectedItem as ComboBoxItem)?.Content?.ToString();
                exam.SugerenciaMaterial = (CmbMaterial.SelectedItem as ComboBoxItem)?.Content?.ToString();

                PatientRepository.SaveClinicalExam(exam);

                MessageBox.Show("Ficha clínica guardada correctamente en el expediente del paciente.", "Éxito", MessageBoxButton.OK, MessageBoxImage.Information);
                this.Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error al guardar: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private string GetCheckedString(params CheckBox[] boxes)
        {
            var list = new List<string>();
            foreach (var b in boxes)
            {
                if (b != null && b.IsChecked == true) list.Add(b.Content.ToString());
            }
            return string.Join(", ", list);
        }

        private void CheckFromString(string data, params CheckBox[] boxes)
        {
            if (string.IsNullOrEmpty(data)) return;
            foreach (var b in boxes)
            {
                if (b != null && data.Contains(b.Content.ToString())) b.IsChecked = true;
            }
        }

        private void SetComboValue(ComboBox cmb, string value)
        {
            if (string.IsNullOrEmpty(value) || cmb == null) return;
            foreach (ComboBoxItem item in cmb.Items)
            {
                if (item.Content.ToString() == value)
                {
                    cmb.SelectedItem = item;
                    break;
                }
            }
        }

        private void OnRefractionChanged(object sender, TextChangedEventArgs e)
        {
            decimal sphOD = Parse(TxtSphereOD.Text); decimal sphOI = Parse(TxtSphereOI.Text);
            decimal cylOD = Parse(TxtCylOD.Text); decimal cylOI = Parse(TxtCylOI.Text);
            decimal add = Parse(TxtAddOD.Text);

            if (ChkMiopia == null) return;

            ChkMiopia.IsChecked = (sphOD < 0 || sphOI < 0);
            ChkHipermetropia.IsChecked = (sphOD > 0 || sphOI > 0);
            ChkAstigmatismo.IsChecked = (cylOD != 0 || cylOI != 0);
            ChkPresbicia.IsChecked = (add > 0);
            ChkEmetropia.IsChecked = (sphOD == 0 && sphOI == 0 && cylOD == 0 && cylOI == 0 && add == 0);
        }

        private void DeleteExam_Click(object sender, RoutedEventArgs e)
        {
            if (_examToEdit != null)
            {
                var result = MessageBox.Show(
                    "¿Está seguro que desea eliminar permanentemente esta ficha clínica?\n\nEsta acción no se puede deshacer.",
                    "Confirmar Eliminación",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Warning);

                if (result == MessageBoxResult.Yes)
                {
                    try
                    {
                        PatientRepository.DeleteClinicalExam(_examToEdit);
                        this.Close();
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show($"No se pudo eliminar: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                }
            }
        }

        private void Cancel_Click(object sender, RoutedEventArgs e) => this.Close();

        private decimal Parse(string t)
        {
            if (decimal.TryParse(t, NumberStyles.Any, CultureInfo.InvariantCulture, out decimal r))
            {
                return r;
            }
            return 0;
        }
    }
}