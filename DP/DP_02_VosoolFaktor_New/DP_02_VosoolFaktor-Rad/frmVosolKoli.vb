Imports Janus.Windows.GridEX

Public Class frmVosolKoli
#Region "Variable AND Constant Declration"
    Const FormTableName = "tblDP_Amalyat"
    Const FormViewName = "qryDP_Amalyat"
    Const FormAddSize = 100
    Const FormOrgSize = 215
    Const GridAddSize = 230

    Dim ErrPro As New ErrorProvider
    Dim Mode As UD_Dll.Enums.GL_ModeForms = UD_Dll.Enums.GL_ModeForms.AddNewRecord
    Dim dsForm As New DataSet
    Dim cmForm As CurrencyManager
    Dim dvForm As DataView
    Dim txtCaption As String
    Private WithEvents BS As New UD_Dll.PassString
    Dim cntCodeSubSystem As Long = 958 '857
    Private SN As Integer

    Dim Flag As Boolean = False

    Dim s As Integer
    Dim tTarikhDP As String
    Dim tSh As Long
    Dim tEbtal As Boolean
    Dim tVazeiat As Long
    Dim tTarikhVazeiat As String
    Dim tSaatVazeiat As String
    Dim tShHEntry As String

    Public DorehFaktor_Varizi As Integer

    Dim flg As Boolean = False ' flag grid
    Private _loading As Boolean = False
    Private _editMode As Boolean = False

    '=-------------------
    Public ccMoshtary As Long = 0
    Public ccFaktorTitr As Long = 0
#End Region
    Private Sub txtCodeMoshtaryS_KeyPress(ByVal sender As Object, ByVal e As System.Windows.Forms.KeyPressEventArgs) Handles txtCodeMoshtaryF.KeyPress
        Try
            If (Asc(e.KeyChar()) < 48 Or Asc(e.KeyChar()) > 57) And (Asc(e.KeyChar()) <> 8) Then
                e.Handled = True
            End If
            If e.KeyChar = Chr(Keys.Space) Then
                Dim objMoshtary As New Forms_dll.frmFO_MoshtarySearch
                Dim StrSql As String

                StrSql = "Select * from qryFO_Moshtary Where CodeMahal=" & CodeMahalFaal & " AND sVazeiat = 3980 "
                StrSql &= " AND Not exists (Select * From tblGL_SecurityData where namekarbar= '" & UserName & "' and CodeSubSystem = 614 and pk = qryFO_Moshtary.ccMoshtary) order by NameMoshtary"

                tCodeMoshtary = ""
                tNameMoshtary = ""
                tccMoshtary = ""
                SearchItem = "CodeMoshtary"
                If txtCodeMoshtaryF.Text.Length <> 0 Then
                    tCodeMoshtary = txtCodeMoshtaryF.Text
                End If
                objMoshtary.MultiSelection = False
                objMoshtary.SetForm(StrSql)
                objMoshtary.ShowDialog()
                txtCodeMoshtaryF.Tag = IIf(IsNothing(objMoshtary.tccMoshtary), 0, objMoshtary.tccMoshtary)
                txtCodeMoshtaryF.Text = IIf(IsNothing(objMoshtary.tCodeMoshtary), "", objMoshtary.tCodeMoshtary)
                lblNameMoshtary.Text = IIf(IsNothing(objMoshtary.tNameMoshtary), "", objMoshtary.tNameMoshtary)

            End If
        Catch sqlExc As SqlException
            MsgBox(sqlExc.Message, MsgBoxStyle.OkOnly + MsgBoxStyle.MsgBoxRight + MsgBoxStyle.MsgBoxRtlReading + MsgBoxStyle.Information, " Error IN DataBase ---->txtCodeMoshtaryS_KeyPress")
        Catch ex As Exception
            MsgBox(ex.Message, MsgBoxStyle.Critical + MsgBoxStyle.MsgBoxRight + MsgBoxStyle.MsgBoxRtlReading, " Error IN ---->txtCodeMoshtaryS_KeyPress")
        End Try

    End Sub
    Private _mandehDaryafti As Double = 0
    Private Sub btnNewRecord_Click(sender As Object, e As EventArgs) Handles btnNewRecord.Click
        If Not IsValidForm("All") Then Return

        Try
            _codeAmalyat = InsertDaryafti()
        Catch ex As Exception
            MsgBox("خطا در ثبت دریافتی: " & ex.Message,
               MsgBoxStyle.Critical Or MsgBoxStyle.MsgBoxRtlReading, "خطا")
            Return
        End Try



        _editMode = True
        GroupBox1.Enabled = True            ' همه‌ی فیلدها فعال
        cmbsNoeSanad.Enabled = False        ' نوع دریافتی قفل
        txtCodeMoshtaryF.Enabled = False    ' مشتری قفل
        btnNewRecord.Enabled = False
        btnEdit.Text = " ویرایش"
        btnEdit.Enabled = True

        LoadMandeh()            ' _mandehDaryafti و Label8 و btnTasvieh.Enabled
        LoadPardakhti()         ' گرید پایین (خالی ولی با ستون‌ها)
        LoadFaktorMandehDar()
    End Sub
    Private _codeAmalyat As Long = 0

    Private Function InsertDaryafti() As Long
        Dim noeCode As Integer = CInt(cmbsNoeSanad.SelectedValue)

        Using cn As New SqlConnection(ConnectionString)
            Using cmd As New SqlCommand("[Treasury].[spVosolFaktor_DaryaftKoli_Insert]", cn)
                cmd.CommandType = CommandType.StoredProcedure

                cmd.Parameters.AddWithValue("@CodeMahal", CodeMahalFaal)
                cmd.Parameters.AddWithValue("@CodeDoreh", CodeDoreh)                 ' TODO: اسم متغیر عمومی
                cmd.Parameters.AddWithValue("@NoeAmalyat", 1)
                cmd.Parameters.AddWithValue("@ccMoshtary", CInt(txtCodeMoshtaryF.Tag))
                cmd.Parameters.AddWithValue("@sNoeSanad", noeCode)
                cmd.Parameters.AddWithValue("@Mablagh", CLng(txtMablagh.Text.Replace(",", "")))
                If noeCode = 65 Then
                    cmd.Parameters.AddWithValue("@ccShomarehHesab", CInt(cmbShomarehHesab_B.SelectedValue))
                Else
                    cmd.Parameters.AddWithValue("@ccShomarehHesab", CInt(cmbShomarehHesab_S.SelectedValue))
                End If


                cmd.Parameters.AddWithValue("@CodeFard", IIf(IsNothing(cmbFard.SelectedValue), 0, cmbFard.SelectedValue))


                cmd.Parameters.AddWithValue("@ShomarehResidMovaghat", 0.0)
                cmd.Parameters.AddWithValue("@Noe2", 4417)
                cmd.Parameters.AddWithValue("@TarikhDP", mskTarikhDP.Text)

                If mskTarikhSanad.Text.Trim().Length = 0 Then
                    cmd.Parameters.AddWithValue("@TarikhSanad", DBNull.Value)
                Else
                    cmd.Parameters.AddWithValue("@TarikhSanad", mskTarikhSanad.Text)
                End If

                ' ---- اطلاعات چک (فقط 64) ----
                If noeCode = 64 Then

                    cmd.Parameters.AddWithValue("@ShomarehSanad", IIf(Len(txtShomarehSanad.Text) = 0, "0", txtShomarehSanad.Text))
                    cmd.Parameters.AddWithValue("@NameTarafSanad", "")

                    Dim bankVal As Integer = 0
                    If Not IsNothing(cmbBankSanad.SelectedValue) AndAlso Not IsDBNull(cmbBankSanad.SelectedValue) Then
                        bankVal = CInt(cmbBankSanad.SelectedValue)
                    End If
                    cmd.Parameters.AddWithValue("@sBankSanad", bankVal)
                    cmd.Parameters.AddWithValue("@ShomarehHesabSanad", IIf(Len(txtShomarehHesabSanad.Text) = 0, 0, txtShomarehHesabSanad.Text))
                    cmd.Parameters.AddWithValue("@ShobehSanad", IIf(Len(txtShobehSanad.Text) = 0, 0, txtShobehSanad.Text))
                    cmd.Parameters.AddWithValue("@CodeShobehSanad", IIf(Len(txtCodeShobehSanad.Text) = 0, 0, txtCodeShobehSanad.Text))
                    cmd.Parameters.AddWithValue("@SeriAdadi", IIf(Len(mskSeriAdadi.Text) = 0, 0, mskSeriAdadi.Text))
                    cmd.Parameters.AddWithValue("@ShomarehSayadi", IIf(Len(txtSayadi.Text) = 0, 0, txtSayadi.Text))
                    cmd.Parameters.AddWithValue("@IsElectronic", IIf(chkElectronic.Checked, 1, 0))


                Else
                    cmd.Parameters.AddWithValue("@ShomarehSanad", "")
                    cmd.Parameters.AddWithValue("@NameTarafSanad", "")
                    cmd.Parameters.AddWithValue("@sBankSanad", 0)
                    cmd.Parameters.AddWithValue("@ShomarehHesabSanad", "")
                    cmd.Parameters.AddWithValue("@ShobehSanad", "")
                    cmd.Parameters.AddWithValue("@CodeShobehSanad", "")
                    cmd.Parameters.AddWithValue("@SeriAdadi", "")
                    cmd.Parameters.AddWithValue("@ShomarehSayadi", "")
                    cmd.Parameters.AddWithValue("@IsElectronic", 0)

                End If

                cmd.Parameters.AddWithValue("@IsKartKhan", IIf(chkKartKhan.Checked, 1, 0))

                cmd.Parameters.AddWithValue("@TarikhVazeiat", TarikhEmrooz)
                cmd.Parameters.AddWithValue("@Sharh", txtTozihat.Text)                 ' TODO: اسم کنترل شرح
                cmd.Parameters.AddWithValue("@UserName", UserName)                   ' TODO: اسم متغیر عمومی

                ' پارامتر خروجی: برای خروجی ناچار باید نوع و جهت مشخص بشه
                Dim pOut As SqlParameter = cmd.Parameters.Add("@CodeAmalyat", SqlDbType.BigInt)
                pOut.Direction = ParameterDirection.Output


                Dim pErr As New SqlParameter("@ErrorMessage", SqlDbType.NVarChar, 4000)
                pErr.Direction = ParameterDirection.Output
                cmd.Parameters.Add(pErr)


                cn.Open()
                cmd.ExecuteNonQuery()


                Dim code As Long = 0
                If Not IsDBNull(pOut.Value) Then code = CLng(pOut.Value)

                If code <= 0 Then
                    Dim msg As String = If(IsDBNull(pErr.Value), "", CStr(pErr.Value))
                    Throw New Exception("ثبت دریافتی انجام نشد. " & msg)
                End If

                Return code
                'Return CLng(pOut.Value)
            End Using
        End Using
    End Function


    Private Function IsValidForm(ByVal CheckField As String) As Boolean
        IsValidForm = False


        ' ---------- مشتری (اول از همه) ----------
        If CheckField = "txtCodeMoshtaryF" Or CheckField = "All" Then
            If IsNothing(txtCodeMoshtaryF.Tag) OrElse txtCodeMoshtaryF.Tag.ToString().Trim().Length = 0 Then
                ErrPro.SetError(Me.txtCodeMoshtaryF, "مشتری را انتخاب کنید")
                MsgBox("مشتری را انتخاب کنید", MsgBoxStyle.OkOnly + MsgBoxStyle.MsgBoxRight + MsgBoxStyle.MsgBoxRtlReading + MsgBoxStyle.Information, "ذخيره")
                txtCodeMoshtaryF.Focus()
                Exit Function
            End If
            ErrPro.SetError(Me.txtCodeMoshtaryF, "")
        End If
        ' ---------- نوع دریافتی ----------
        If CheckField = "cmbsNoeSanad" Or CheckField = "All" Then
            If IsNothing(cmbsNoeSanad.SelectedValue) Then
                ErrPro.SetError(Me.cmbsNoeSanad, "نوع دریافتی را انتخاب کنید")
                MsgBox("نوع دریافتی را انتخاب کنید", MsgBoxStyle.OkOnly + MsgBoxStyle.MsgBoxRight + MsgBoxStyle.MsgBoxRtlReading + MsgBoxStyle.Information, "ذخيره")
                cmbsNoeSanad.Focus()
                Exit Function
            End If
            ErrPro.SetError(Me.cmbsNoeSanad, "")
        End If

        Dim noeCode As Integer = 0
        If Not IsNothing(cmbsNoeSanad.SelectedValue) Then
            noeCode = CInt(cmbsNoeSanad.SelectedValue)
        End If

        ' ---------- صندوق: نقد و چک (63 و 64) ----------
        If CheckField = "cmbShomarehHesab_S" Or CheckField = "All" Then
            If (noeCode = 63 Or noeCode = 64) AndAlso IsNothing(cmbShomarehHesab_S.SelectedValue) Then
                ErrPro.SetError(Me.cmbShomarehHesab_S, "صندوق را وارد کنيد")
                MsgBox("صندوق را وارد کنيد", MsgBoxStyle.OkOnly + MsgBoxStyle.MsgBoxRight + MsgBoxStyle.MsgBoxRtlReading + MsgBoxStyle.Information, "ذخيره")
                cmbShomarehHesab_S.Focus()
                Exit Function
            End If
            ErrPro.SetError(Me.cmbShomarehHesab_S, "")
        End If

        ' ---------- شماره حساب بانکی: حواله/پوز (65) ----------
        If CheckField = "cmbShomarehHesab_B" Or CheckField = "All" Then
            If noeCode = 65 AndAlso IsNothing(cmbShomarehHesab_B.SelectedValue) Then
                ErrPro.SetError(Me.cmbShomarehHesab_B, "شماره حساب را وارد کنيد")
                MsgBox("شماره حساب را وارد کنيد", MsgBoxStyle.OkOnly + MsgBoxStyle.MsgBoxRight + MsgBoxStyle.MsgBoxRtlReading + MsgBoxStyle.Information, "ذخيره")
                cmbShomarehHesab_B.Focus()
                Exit Function
            End If
            ErrPro.SetError(Me.cmbShomarehHesab_B, "")
        End If

        ' ---------- تاریخ دریافت (برای هر سه نوع) ----------
        If CheckField = "mskTarikhDP" Or CheckField = "All" Then
            If Len(mskTarikhDP.Text.ToString) <> 0 Then
                If Not objTarikh.IsShDate(mskTarikhDP.Text.ToString) Then
                    mskTarikhDP.Focus()
                    Exit Function
                End If
            Else
                ErrPro.SetError(Me.mskTarikhDP, "تاريخ " & " راوارد کنيد")
                MsgBox("تاريخ " & " راوارد کنيد", MsgBoxStyle.OkOnly + MsgBoxStyle.MsgBoxRight + MsgBoxStyle.MsgBoxRtlReading + MsgBoxStyle.Information, "ذخيره")
                mskTarikhDP.Focus()
                Exit Function
            End If

            If mskTarikhDP.Text > TarikhEmrooz Then
                ErrPro.SetError(Me.mskTarikhDP, "تاريخ دریافت نمی تواند جلوتر از تاریخ روز باشد.")
                MsgBox("تاريخ دریافت نمی تواند جلوتر از تاریخ روز باشد.", MsgBoxStyle.OkOnly + MsgBoxStyle.MsgBoxRight + MsgBoxStyle.MsgBoxRtlReading + MsgBoxStyle.Information, "ذخيره")
                mskTarikhDP.Focus()
                Exit Function
            End If
            ErrPro.SetError(Me.mskTarikhDP, "")
        End If

        ' ---------- تاریخ سررسید: چک اجباری، حواله/پوز اختیاری ----------
        If CheckField = "mskTarikhSanad" Or CheckField = "All" Then
            If noeCode = 64 Then
                If Len(mskTarikhSanad.Text.ToString) <> 0 Then
                    If Not objTarikh.IsShDate(mskTarikhSanad.Text.ToString) Then
                        mskTarikhSanad.Focus()
                        Exit Function
                    End If
                Else
                    ErrPro.SetError(Me.mskTarikhSanad, "تاريخ سر رسید " & " راوارد کنيد")
                    MsgBox("تاريخ سر رسید  " & " راوارد کنيد", MsgBoxStyle.OkOnly + MsgBoxStyle.MsgBoxRight + MsgBoxStyle.MsgBoxRtlReading + MsgBoxStyle.Information, "ذخيره")
                    mskTarikhSanad.Focus()
                    Exit Function
                End If
            End If

            If (noeCode = 64 Or noeCode = 65) AndAlso mskTarikhSanad.Text.Length <> 0 AndAlso mskTarikhSanad.Text < mskTarikhDP.Text Then
                ErrPro.SetError(mskTarikhSanad, "تاریخ سررسید نمیتواند پیش از تاریخ دریافت باشد.")
                MsgBox("تاریخ سررسید نمیتواند پیش از تاریخ دریافت باشد.", MsgBoxStyle.OkOnly + MsgBoxStyle.MsgBoxRight + MsgBoxStyle.MsgBoxRtlReading + MsgBoxStyle.Information, "ذخيره")
                mskTarikhSanad.Focus()
                Exit Function
            End If
            ErrPro.SetError(Me.mskTarikhSanad, "")
        End If

        ' ---------- مبلغ ----------
        If CheckField = "txtMablagh" Or CheckField = "All" Then
            Dim amount As Decimal
            If Not Decimal.TryParse(txtMablagh.Text.Replace(",", ""), amount) OrElse amount <= 0 Then
                ErrPro.SetError(txtMablagh, "مبلغ را به‌درستی وارد کنيد")
                MsgBox("مبلغ را به‌درستی وارد کنيد", MsgBoxStyle.OkOnly + MsgBoxStyle.MsgBoxRight + MsgBoxStyle.MsgBoxRtlReading + MsgBoxStyle.Information, "ذخيره")
                txtMablagh.Focus()
                Exit Function
            End If
            ErrPro.SetError(Me.txtMablagh, "")
        End If
        If noeCode = 64 Then
            If CheckField = "txtShomarehSanad" Or CheckField = "All" Then
                If txtShomarehSanad.Text.Length = 0 Then
                    ErrPro.SetError(txtShomarehSanad, "شماره را وارد کنيد")
                    MsgBox("شماره را وارد کنيد", MsgBoxStyle.OkOnly + MsgBoxStyle.MsgBoxRight + MsgBoxStyle.MsgBoxRtlReading + MsgBoxStyle.Information, "ذخيره")
                    txtShomarehSanad.Focus()
                    Exit Function
                End If
                ErrPro.SetError(Me.txtShomarehSanad, "")
            End If


            If _editMode = False Then
                If objTools.ConvertNulls(objTools.DCount("ShomarehSanad", "tblDP_Amalyat", " ShomarehSanad= '" & txtShomarehSanad.Text & "' "), 0) >= 1 Then
                    If MsgBox("شماره چک تکراری وارد شده است، رکورد ذخیره شود ؟", MsgBoxStyle.YesNo + MsgBoxStyle.Question + MsgBoxStyle.MsgBoxRtlReading + MsgBoxStyle.MsgBoxRight + MsgBoxStyle.DefaultButton2, "تایید") = MsgBoxResult.No Then
                        txtShomarehSanad.Focus()
                        ErrPro.SetError(Me.txtShomarehSanad, "شماره چک تکراری وارد شده است، رکورد ذخیره شود ؟")
                        Exit Function
                    End If
                Else
                    ErrPro.SetError(Me.txtShomarehSanad, "")
                End If
            End If
            If _editMode = True Then
                If objTools.ConvertNulls(objTools.DCount("ShomarehSanad", "tblDP_Amalyat", " CodeAmalyat not in ( " & _codeAmalyat & ") and  ShomarehSanad= '" & txtShomarehSanad.Text & "' "), 0) >= 1 Then
                    If MsgBox("شماره چک تکراری وارد شده است، رکورد ذخیره شود ؟", MsgBoxStyle.YesNo + MsgBoxStyle.Question + MsgBoxStyle.MsgBoxRtlReading + MsgBoxStyle.MsgBoxRight + MsgBoxStyle.DefaultButton2, "تایید") = MsgBoxResult.No Then
                        txtShomarehSanad.Focus()
                        ErrPro.SetError(Me.txtShomarehSanad, "شماره چک تکراری وارد شده است، رکورد ذخیره شود ؟")
                        Exit Function
                    End If
                Else
                    ErrPro.SetError(Me.txtShomarehSanad, "")
                End If
            End If



        End If

            Return True
    End Function

    Private Sub frmVosolKoli_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        _loading = True
        LoadCombo()
        _loading = False
        Me.ActiveControl = txtCodeMoshtaryF
        ClearForm()
        btnTasvieh.Enabled = False
        txtCodeMoshtaryF.Enabled = True
        objTools.ChangeKbd(UD_Dll.mdlUtility.KBD.Latin)
        btnEdit.Enabled = False
        _editMode = False
    End Sub
    Private Sub frmVosolKoli_Shown(sender As Object, e As EventArgs) Handles Me.Shown
        txtCodeMoshtaryF.Focus()
    End Sub
    Private Sub LoadCombo()
        Try
            Using cn As New SqlConnection(ConnectionString)
                cn.Open()

                ' --- شماره حساب‌ها ---
                Using cmd As New SqlCommand("dbo.sp_DP_Select_ShomarehHesab", cn)
                    cmd.CommandType = CommandType.StoredProcedure
                    cmd.Parameters.Add("@CodeMahal", SqlDbType.Int).Value = CodeMahalFaal
                    If dsForm.Tables.Contains("tblBank") Then dsForm.Tables("tblBank").Clear()
                    Using da As New SqlDataAdapter(cmd)
                        da.Fill(dsForm, "tblBank")
                    End Using
                End Using

                If dsForm.Tables("tblBank").Rows.Count = 0 Then
                    MsgBox("برای استفاده از این فرم ابتدا باید شماره حساب های شرکت را تعریف کنید.",
                       MsgBoxStyle.Information Or MsgBoxStyle.MsgBoxRtlReading, "پیام")
                    Me.Close()
                    Return
                End If

                cmbShomarehHesab_B.DataSource = dsForm.Tables("tblBank").DefaultView
                cmbShomarehHesab_B.DisplayMember = "ShomarehHesabKamel"
                cmbShomarehHesab_B.ValueMember = "ccShomarehHesab"
                cmbShomarehHesab_B.SelectedIndex = -1

                ' --- نوع دریافتی ---
                Using da As New SqlDataAdapter(
                "SELECT Code, Sharh FROM tblGL_ShenasehOmomi " &
                "WHERE CodeAsli = 13 AND CodeFarei = 1 AND Code IN (4, 63, 64, 65)", cn)
                    If dsForm.Tables.Contains("NoeDaryafti") Then dsForm.Tables("NoeDaryafti").Clear()
                    da.Fill(dsForm, "NoeDaryafti")
                End Using
                cmbsNoeSanad.DataSource = dsForm.Tables("NoeDaryafti").DefaultView
                cmbsNoeSanad.DisplayMember = "Sharh"
                cmbsNoeSanad.ValueMember = "Code"
                cmbsNoeSanad.SelectedIndex = -1

                ' --- افراد ---
                Using da As New SqlDataAdapter(
                "SELECT * FROM qryGL_MoshakhasatFardi " &
                "WHERE CodeMahal = @cm AND sVazeiatEstekhdam = 4188 ORDER BY FN", cn)
                    da.SelectCommand.Parameters.Add("@cm", SqlDbType.Int).Value = CodeMahalFaal
                    If dsForm.Tables.Contains("tblFard") Then dsForm.Tables("tblFard").Clear()
                    da.Fill(dsForm, "tblFard")
                End Using
                cmbFard.DataSource = dsForm.Tables("tblFard").DefaultView
                cmbFard.DisplayMember = "FN"
                cmbFard.ValueMember = "CodeFard"
                cmbFard.SelectedIndex = -1

                ' --- صندوق ---
                Using cmd As New SqlCommand("dbo.sp_DP_Select_ShomarehHesabSandogh", cn)
                    cmd.CommandType = CommandType.StoredProcedure
                    cmd.Parameters.Add("@CodeMahal", SqlDbType.Int).Value = CodeMahalFaal
                    If dsForm.Tables.Contains("tblSandogh") Then dsForm.Tables("tblSandogh").Clear()
                    Using da As New SqlDataAdapter(cmd)
                        da.Fill(dsForm, "tblSandogh")
                    End Using
                End Using
                cmbShomarehHesab_S.DataSource = dsForm.Tables("tblSandogh").DefaultView
                cmbShomarehHesab_S.DisplayMember = "ShomarehHesabKamel"
                cmbShomarehHesab_S.ValueMember = "ccShomarehHesab"
                cmbShomarehHesab_S.SelectedIndex = -1

                ' --- بانک سند (با ردیف خالی در ابتدا) ---
                Using da As New SqlDataAdapter(
                "SELECT CAST(NULL AS int) AS Code, N'' AS Sharh, 0 AS SortKey " &
                "UNION ALL " &
                "SELECT Code, Sharh, 1 AS SortKey FROM tblGL_ShenasehOmomi " &
                "WHERE (CodeAsli = 6 AND CodeFarei <> 0) OR (Code = 0 AND Dideh = 1) " &
                "ORDER BY SortKey, Sharh", cn)
                    If dsForm.Tables.Contains("ComboBank") Then dsForm.Tables("ComboBank").Clear()
                    da.Fill(dsForm, "ComboBank")
                End Using
                cmbBankSanad.DataSource = dsForm.Tables("ComboBank").DefaultView
                cmbBankSanad.DisplayMember = "Sharh"
                cmbBankSanad.ValueMember = "Code"
                cmbBankSanad.SelectedIndex = 0
            End Using

        Catch ex As Exception
            MsgBox("خطا در بارگذاری اطلاعات اولیه: " & ex.Message,
               MsgBoxStyle.Critical Or MsgBoxStyle.MsgBoxRtlReading, "خطا")
        End Try
    End Sub


    Private Sub txtCodeMoshtary_TextChanged(ByVal sender As System.Object, ByVal e As System.EventArgs) Handles txtCodeMoshtaryF.TextChanged
        Dim Criteria As String = ""
        Dim Tozihat As String = objTools.DLookup("Tozihat", "tblFO_Moshtary", "ccMoshtary = " & ccMoshtary)
        Criteria = "CodeMahal=" & CodeMahalFaal
        Criteria &= " AND Not exists (Select * From tblGL_SecurityData where namekarbar= '" & UserName & "' and CodeSubSystem = 614 and pk = qryFO_Moshtary.ccMoshtary) "
        Criteria &= " And CodeMoshtary = '" & IIf(IsNothing(Me.txtCodeMoshtaryF.Text), 0, Me.txtCodeMoshtaryF.Text) & "'"
        Criteria &= " AND sVazeiat = " & UD_Dll.Enums.FO_VaziatMoshtary.Faal
        Me.lblNameMoshtary.Text = objTools.ConvertNulls(objTools.DLookup("NameMoshtary", "qryFO_Moshtary", Criteria), "")
        Me.txtCodeMoshtaryF.Tag = objTools.ConvertNulls(objTools.DLookup("ccMoshtary", "qryFO_Moshtary", Criteria), "")
        lblNameMoshtary.Visible = True

    End Sub


    Private Sub SetVisibilityByNoeSanad()
        Dim noeCode As Integer = 0
        If Not IsNothing(cmbsNoeSanad.SelectedValue) Then
            If IsNumeric(cmbsNoeSanad.SelectedValue) Then
                noeCode = CInt(cmbsNoeSanad.SelectedValue)
            End If
        End If

        Dim showSandogh As Boolean = (noeCode = 63 Or noeCode = 64)
        Dim showBank As Boolean = (noeCode = 65)
        Dim showCheck As Boolean = (noeCode = 64)


        chkKartKhan.Visible = showBank          ' showBank = (noeCode = 65)
        If Not showBank Then chkKartKhan.Checked = False
        cmbShomarehHesab_S.Visible = showSandogh
        Label3.Visible = showSandogh
        Label1.Visible = showBank

        cmbShomarehHesab_B.Visible = showBank
        Label3.Visible = showBank
        Label1.Visible = showSandogh
        GroupBox3.Visible = showCheck

        ' مقدار کنترل‌های مخفی‌شده پاک بشه تا اشتباهاً ذخیره نشه
        If Not showSandogh Then cmbShomarehHesab_S.SelectedIndex = -1
        If Not showBank Then cmbShomarehHesab_B.SelectedIndex = -1
        If Not showCheck Then ClearCheckFields()
    End Sub
    Private Sub cmbsNoeSanad_SelectedIndexChanged(ByVal sender As Object, ByVal e As EventArgs) Handles cmbsNoeSanad.SelectedIndexChanged
        If _loading Then Return
        SetVisibilityByNoeSanad()
    End Sub
    Private Sub ClearCheckFields()
        Dim c As Control
        For Each c In GroupBox3.Controls
            If TypeOf c Is TextBox Then
                CType(c, TextBox).Text = ""
            ElseIf TypeOf c Is MaskedTextBox Then
                CType(c, MaskedTextBox).Text = ""
            ElseIf TypeOf c Is ComboBox Then
                CType(c, ComboBox).SelectedIndex = -1
            ElseIf TypeOf c Is CheckBox Then
                CType(c, CheckBox).Checked = False
            End If
        Next
    End Sub
    Private Sub ClearForm()
        _loading = True

        ' ---------- مشتری ----------
        txtCodeMoshtaryF.Text = ""
        txtCodeMoshtaryF.Tag = Nothing
        lblNameMoshtary.Text = ""
        txtTozihat.Text = ""
        txtSearchFard.Text = ""

        ' ---------- ثبت دریافتی ----------
        cmbsNoeSanad.SelectedIndex = -1
        cmbShomarehHesab_S.SelectedIndex = -1
        cmbShomarehHesab_B.SelectedIndex = -1
        cmbFard.SelectedIndex = -1
        cmbFard.SelectedIndex = -1
        If cmbBankSanad.Items.Count > 0 Then cmbBankSanad.SelectedIndex = 0

        mskTarikhDP.Text = ""
        mskTarikhSanad.Text = ""
        txtMablagh.Text = ""
        chkKartKhan.Checked = False
        mskTarikhDP.Text = TarikhEmrooz
        ' ---------- فیلدهای چک ----------
        ClearCheckFields()
        GroupBox3.Visible = False

        ' ---------- پاک کردن پیام‌های خطا ----------
        ErrPro.SetError(txtCodeMoshtaryF, "")
        ErrPro.SetError(cmbsNoeSanad, "")
        ErrPro.SetError(cmbShomarehHesab_S, "")
        ErrPro.SetError(cmbShomarehHesab_B, "")
        ErrPro.SetError(mskTarikhDP, "")
        ErrPro.SetError(mskTarikhSanad, "")
        ErrPro.SetError(txtMablagh, "")

        _loading = False

        SetVisibilityByNoeSanad()
        Me.ActiveControl = txtCodeMoshtaryF
    End Sub
    Private _dtFaktor As DataTable

    Private Sub LoadFaktorMandehDar()
        Try
            _dtFaktor = New DataTable("tblFaktorMandehDar")

            Using cn As New SqlConnection(ConnectionString)
                Using cmd As New SqlCommand("[Treasury].[spVosolFaktor_DaryaftKoli_LoadFaktorMandehDar]", cn)
                    cmd.CommandType = CommandType.StoredProcedure
                    cmd.Parameters.AddWithValue("@ccMoshtary", CInt(txtCodeMoshtaryF.Tag))
                    Using da As New SqlDataAdapter(cmd)
                        da.Fill(_dtFaktor)
                    End Using
                End Using
            End Using
            ' ستون تایید (محلی، در دیتابیس نیست)
            Dim cTaeed As New DataColumn("Taeed", GetType(Boolean))
            cTaeed.DefaultValue = False
            _dtFaktor.Columns.Add(cTaeed)

            SetGrid()
            GridEXFaktor.DataSource = _dtFaktor



        Catch ex As Exception
            MsgBox("خطا در بارگذاری فاکتورهای مانده‌دار: " & ex.Message,
               MsgBoxStyle.Critical Or MsgBoxStyle.MsgBoxRtlReading, "خطا")
        End Try
    End Sub

    Private Sub SetGrid()
        Dim col As GridEXColumn
        If GridEXFaktor.RootTable Is Nothing Then
            GridEXFaktor.RootTable = New GridEXTable()
        End If
        With GridEXFaktor
            .RootTable.Columns.Clear()
            .AllowEdit = InheritableBoolean.True
            .AllowAddNew = InheritableBoolean.False
            .AllowDelete = InheritableBoolean.False
            .RightToLeft = Windows.Forms.RightToLeft.Yes
            .GroupByBoxVisible = False
            .SelectionMode = SelectionMode.SingleSelection
        End With

        ' ---- ستون تایید (چک‌باکس) ----
        col = GridEXFaktor.RootTable.Columns.Add("Taeed", ColumnType.CheckBox)
        col.Caption = "تایید"
        col.DataMember = "Taeed"
        col.EditType = EditType.CheckBox
        col.Width = 50
        col.AllowSort = False

        ' ---- شماره فاکتور ----
        col = GridEXFaktor.RootTable.Columns.Add("FaktorShomareh", ColumnType.Text)
        col.Caption = "شماره فاکتور"
        col.DataMember = "FaktorShomareh"
        col.Width = 120
        col.EditType = EditType.NoEdit

        ' ---- تاریخ فاکتور ----
        col = GridEXFaktor.RootTable.Columns.Add("FaktorTarikh", ColumnType.Text)
        col.Caption = "تاریخ فاکتور"
        col.DataMember = "FaktorTarikh"
        col.Width = 120
        col.EditType = EditType.NoEdit

        ' ---- مبلغ کل ----
        col = GridEXFaktor.RootTable.Columns.Add("JamKol", ColumnType.Text)
        col.Caption = "مبلغ کل"
        col.DataMember = "JamKol"
        col.Width = 150
        col.EditType = EditType.NoEdit
        col.FormatString = "#,##0"
        col.TextAlignment = TextAlignment.Center


        ' ---- مانده فاکتور ----
        col = GridEXFaktor.RootTable.Columns.Add("MandehFaktor", ColumnType.Text)
        col.Caption = "مانده فاکتور"
        col.DataMember = "MandehFaktor"
        col.Width = 150
        col.EditType = EditType.NoEdit
        col.FormatString = "#,##0"
        col.TextAlignment = TextAlignment.Center
    End Sub
    Private _dtPardakhti As DataTable

    Private Sub btnTasvieh_Click(ByVal sender As Object, ByVal e As EventArgs) Handles btnTasvieh.Click
        If _codeAmalyat = 0 Then
            MsgBox("ابتدا دریافتی را ذخیره کنید.", MsgBoxStyle.Exclamation Or MsgBoxStyle.MsgBoxRtlReading, "پیام")
            Return
        End If

        ' رشته‌ی فاکتورهای تیک‌خورده
        Dim strFaktor As String = ""
        Dim cnt As Integer = 0
        Dim r As DataRow
        For Each r In _dtFaktor.Rows
            If Not IsDBNull(r("Taeed")) AndAlso CBool(r("Taeed")) Then
                If cnt > 0 Then strFaktor &= ","
                strFaktor &= r("ccFaktorTitr").ToString()
                cnt += 1
            End If
        Next

        If cnt = 0 Then
            MsgBox("حداقل یک فاکتور را تیک بزنید.", MsgBoxStyle.Exclamation Or MsgBoxStyle.MsgBoxRtlReading, "پیام")
            Return
        End If

        Dim oldFaktor As Integer = 0
        If chkOldFaktor.Checked Then oldFaktor = 1

        Try
            ' 1) تسویه
            Using cn As New SqlConnection(ConnectionString)
                Using cmd As New SqlCommand("[Treasury].[spVosolFaktor_DaryaftKoli_Tasvieh]", cn)   ' TODO: اسم SP
                    cmd.CommandType = CommandType.StoredProcedure
                    cmd.Parameters.AddWithValue("@CodeAmalyat", _codeAmalyat)
                    cmd.Parameters.AddWithValue("@StrFaktor", strFaktor)
                    cmd.Parameters.AddWithValue("@OldFaktor", oldFaktor)
                    cn.Open()
                    cmd.ExecuteNonQuery()
                End Using
            End Using

            ' 2) مانده‌ی دریافتی -> Label8
            LoadMandeh()

            ' 3) پرداختی‌های این دریافتی -> گرید پایین
            LoadPardakhti()

            ' 4) فاکتورهای مانده‌دار دوباره لود شوند
            LoadFaktorMandehDar()
            chkOldFaktor.Checked = False
        Catch ex As Exception
            MsgBox("خطا در تسویه: " & ex.Message, MsgBoxStyle.Critical Or MsgBoxStyle.MsgBoxRtlReading, "خطا")
        End Try
    End Sub
    Private Sub LoadMandeh()
        Dim dt As DataTable = ExecSP("[Treasury].[spVosolFaktor_DaryaftKoli_Mandeh]",
                                     New SqlParameter("@CodeAmalyat", _codeAmalyat))     ' TODO: اسم SP و پارامتر
        If dt.Rows.Count > 0 Then
            _mandehDaryafti = CDbl(dt.Rows(0)("Mandeh"))
            Label8.Text = _mandehDaryafti.ToString("#,##0")
        Else
            _mandehDaryafti = 0
        End If

        btnTasvieh.Enabled = (_mandehDaryafti > 0)
    End Sub

    Private Sub LoadPardakhti()
        _dtPardakhti = ExecSP("[Treasury].[spVosolFaktor_DaryaftKoli_LoadPardakhti]",
                              New SqlParameter("@CodeAmalyat", _codeAmalyat))            ' TODO: اسم SP و پارامتر
        SetGridPardakhti()
        GridEXPardakhti.DataSource = _dtPardakhti
    End Sub
    Private Function ExecSP(ByVal spName As String, ByVal ParamArray p() As SqlParameter) As DataTable
        Dim dt As New DataTable()
        Using cn As New SqlConnection(ConnectionString)
            Using cmd As New SqlCommand(spName, cn)
                cmd.CommandType = CommandType.StoredProcedure
                Dim x As SqlParameter
                For Each x In p
                    cmd.Parameters.Add(x)
                Next
                Using da As New SqlDataAdapter(cmd)
                    da.Fill(dt)
                End Using
            End Using
        End Using
        Return dt
    End Function
    Private Sub SetGridPardakhti()
        Dim col As GridEXColumn
        If GridEXPardakhti.RootTable Is Nothing Then
            GridEXPardakhti.RootTable = New GridEXTable()
        End If
        With GridEXPardakhti
            .RootTable.Columns.Clear()
            .AllowEdit = InheritableBoolean.False
            .AllowAddNew = InheritableBoolean.False
            .AllowDelete = InheritableBoolean.False
            .RightToLeft = Windows.Forms.RightToLeft.Yes
            .GroupByBoxVisible = False
        End With

        ' ---- شماره فاکتور ----
        col = GridEXPardakhti.RootTable.Columns.Add("FaktorShomareh", ColumnType.Text)
        col.Caption = "شماره فاکتور"
        col.DataMember = "FaktorShomareh"
        col.Width = 100
        col.EditType = EditType.NoEdit

        ' ---- تاریخ فاکتور ----
        col = GridEXPardakhti.RootTable.Columns.Add("FaktorTarikh", ColumnType.Text)
        col.Caption = "تاریخ فاکتور"
        col.DataMember = "FaktorTarikh"
        col.Width = 90
        col.EditType = EditType.NoEdit

        ' ---- مبلغ کل فاکتور ----
        col = GridEXPardakhti.RootTable.Columns.Add("JamKol", ColumnType.Text)
        col.Caption = "مبلغ کل"
        col.DataMember = "JamKol"
        col.Width = 110
        col.EditType = EditType.NoEdit
        col.FormatString = "#,##0"
        col.TextAlignment = TextAlignment.Center

        ' ---- مبلغ بسته‌شده ----
        col = GridEXPardakhti.RootTable.Columns.Add("MablaghBastehShodeh", ColumnType.Text)
        col.Caption = "مبلغ بسته‌شده"
        col.DataMember = "MablaghBastehShodeh"
        col.Width = 110
        col.EditType = EditType.NoEdit
        col.FormatString = "#,##0"
        col.TextAlignment = TextAlignment.Center

        ' ---- نوع دریافتی ----
        col = GridEXPardakhti.RootTable.Columns.Add("NoeDaryafti", ColumnType.Text)
        col.Caption = "نوع دریافتی"
        col.DataMember = "NoeDaryafti"
        col.Width = 200
        col.EditType = EditType.NoEdit

        col = GridEXPardakhti.RootTable.Columns.Add("ccAmalyatFaktor", ColumnType.Text)
        col.DataMember = "ccAmalyatFaktor"
        col.Visible = False
    End Sub

    Private Sub btnCancel_Click(sender As Object, e As EventArgs) Handles btnCancel.Click
        ' اگه دریافتی ثبت شده و هنوز مبلغی از اون تخصیص داده نشده، هشدار بده
        If _codeAmalyat <> 0 AndAlso _mandehDaryafti > 0 Then
            Dim res As MsgBoxResult = MsgBox(
            "مبلغ " & _mandehDaryafti.ToString("#,##0") & " از این دریافتی هنوز به فاکتوری بسته نشده است." & vbCrLf &
            "آیا مایل به خروج هستید؟",
            MsgBoxStyle.YesNo Or MsgBoxStyle.Question Or MsgBoxStyle.MsgBoxRtlReading Or MsgBoxStyle.MsgBoxRight, "تایید")
            If res = MsgBoxResult.No Then Return
        End If

        ResetAll()
    End Sub

    Private Sub ResetAll()
        ' وضعیت دریافتی
        _codeAmalyat = 0
        _mandehDaryafti = 0
        Label8.Text = ""

        ' گریدها
        _dtFaktor = Nothing
        _dtPardakhti = Nothing
        GridEXFaktor.DataSource = Nothing
        GridEXPardakhti.DataSource = Nothing

        chkOldFaktor.Checked = False

        ' فعال کردن دوباره‌ی سمت راست
        GroupBox1.Enabled = True       ' TODO: اسم GroupBox سمت راست
        btnNewRecord.Enabled = True
        btnTasvieh.Enabled = False
        txtCodeMoshtaryF.Enabled = True

        _editMode = False
        btnEdit.Text = "ویرایش"
        btnEdit.Enabled = False
        cmbsNoeSanad.Enabled = True
        ClearForm()
    End Sub

    Private Sub btnLoad_Click(sender As Object, e As EventArgs) Handles btnLoad.Click
        Dim f As New frmDaryaftiList()
        If f.ShowDialog(Me) = Windows.Forms.DialogResult.OK AndAlso f.SelectedCodeAmalyat <> 0 Then
            ContinueDaryafti(f.SelectedCodeAmalyat, f.SelectedccMoshtary)
        End If
    End Sub

    'Private Sub ContinueDaryafti(ByVal codeAmalyat As Long, ByVal ccMoshtary As Long)
    '    _codeAmalyat = codeAmalyat
    '    LoadDaryaftiInfo()
    '    txtCodeMoshtaryF.Tag = ccMoshtary

    '    _editMode = False
    '    GroupBox1.Enabled = False
    '    btnNewRecord.Enabled = False
    '    btnEdit.Text = "ویرایش"
    '    btnEdit.Enabled = True


    '    LoadMandeh()            ' Label8
    '    LoadPardakhti()         ' گرید پایین
    '    LoadFaktorMandehDar()   ' گرید فاکتورهای مانده‌دار
    'End Sub

    Private Sub ContinueDaryafti(ByVal codeAmalyat As Long, ByVal ccMoshtary As Long)
        _codeAmalyat = codeAmalyat
        LoadDaryaftiInfo()
        txtCodeMoshtaryF.Tag = ccMoshtary

        _editMode = True
        GroupBox1.Enabled = True            ' همه‌ی فیلدها فعال
        cmbsNoeSanad.Enabled = False        ' نوع دریافتی قفل
        txtCodeMoshtaryF.Enabled = False    ' مشتری قفل
        btnNewRecord.Enabled = False
        btnEdit.Text = " ویرایش"
        btnEdit.Enabled = True

        LoadMandeh()
        LoadPardakhti()
        LoadFaktorMandehDar()
        'btnTasvieh.Enabled = False          ' تا وقتی در مد ویرایش است
    End Sub
    Private Sub LoadDaryaftiInfo()
        Dim dt As DataTable = ExecSP("[Treasury].[spVosolFaktor_DaryaftKoli_Get]",
                                 New SqlParameter("@CodeAmalyat", _codeAmalyat))
        If dt.Rows.Count = 0 Then Return
        Dim r As DataRow = dt.Rows(0)

        _loading = True

        ' مشتری
        txtCodeMoshtaryF.Tag = r("ccMoshtary").ToString()
        lblNameMoshtary.Text = r("NameMoshtary").ToString()
        txtCodeMoshtaryF.Text = r("CodeMoshtary").ToString()
        ' نوع دریافتی
        cmbsNoeSanad.SelectedValue = CInt(r("sNoeSanad"))

        ' صندوق یا بانک
        If CInt(r("sNoeSanad")) = 65 Then
            cmbShomarehHesab_B.SelectedValue = CInt(r("ccShomarehHesab"))
        Else
            cmbShomarehHesab_S.SelectedValue = CInt(r("ccShomarehHesab"))
        End If

        ' آورنده وجه
        If CInt(r("CodeFard")) = 0 Then
            cmbFard.SelectedIndex = -1
        Else
            cmbFard.SelectedValue = CInt(r("CodeFard"))
        End If

        mskTarikhDP.Text = r("TarikhDP").ToString()
        mskTarikhSanad.Text = r("TarikhSanad").ToString()
        txtMablagh.Text = CDbl(r("Mablagh")).ToString("#,##0")
        txtTozihat.Text = r("Sharh").ToString()

        ' فیلدهای چک
        txtShomarehSanad.Text = r("ShomarehSanad").ToString()
        txtShomarehHesabSanad.Text = r("ShomarehHesabSanad").ToString()
        txtShobehSanad.Text = r("ShobehSanad").ToString()
        txtCodeShobehSanad.Text = r("CodeShobehSanad").ToString()
        If CInt(r("sBankSanad")) = 0 Then
            cmbBankSanad.SelectedIndex = 0
        Else
            cmbBankSanad.SelectedValue = CInt(r("sBankSanad"))
        End If
        If Not IsDBNull(r("SeriAdadi")) Then mskSeriAdadi.Text = r("SeriAdadi").ToString()
        If Not IsDBNull(r("ShomarehSayadi")) Then txtSayadi.Text = r("ShomarehSayadi").ToString()
        If Not IsDBNull(r("IsElectronic")) Then chkElectronic.Checked = CBool(r("IsElectronic"))
        If Not IsDBNull(r("IsKartKhan")) Then chkKartKhan.Checked = CBool(r("IsKartKhan"))
        _loading = False
        SetVisibilityByNoeSanad()
    End Sub

    Private Sub txtSearchFard_TextChanged(sender As Object, e As EventArgs) Handles txtSearchFard.TextChanged

        If dsForm.Tables.Contains("tblFard") Then

            If cmbFard.DataSource Is dsForm.Tables("tblFard").DefaultView Then

                Dim txt As String = txtSearchFard.Text.Trim() _
                    .Replace(ChrW(&H64A), ChrW(&H6CC)) _
                    .Replace(ChrW(&H649), ChrW(&H6CC)) _
                    .Replace(ChrW(&H643), ChrW(&H6A9)) _
                    .Replace("'", "''")

                dsForm.Tables("tblFard").DefaultView.Sort = "CodeFard"
                If txt = "" Then
                    dsForm.Tables("tblFard").DefaultView.RowFilter = ""
                Else
                    dsForm.Tables("tblFard").DefaultView.RowFilter = "FN Like '%" & txt & "%'"
                End If


            End If

        End If

        If txtSearchFard.Text = "" Then
            cmbFard.SelectedIndex = -1
        End If
    End Sub

    Private Sub GridEXPardakhti_KeyDown(ByVal sender As Object, ByVal e As KeyEventArgs) Handles GridEXPardakhti.KeyDown
        If e.KeyCode <> Keys.Delete Then Return
        If _codeAmalyat = 0 Then Return

        Dim gr As GridEXRow = GridEXPardakhti.GetRow()
        If gr Is Nothing OrElse gr.RowType <> RowType.Record Then Return

        If MsgBox("این پرداختی حذف شود؟",
                  MsgBoxStyle.YesNo Or MsgBoxStyle.Question Or MsgBoxStyle.MsgBoxRtlReading, "تایید") = MsgBoxResult.No Then Return

        Try
            Using cn As New SqlConnection(ConnectionString)
                Using cmd As New SqlCommand("[Treasury].[spVosolFaktor_DaryaftKoli_DeletePardakhti]", cn)
                    cmd.CommandType = CommandType.StoredProcedure
                    cmd.Parameters.AddWithValue("@CodeAmalyat", _codeAmalyat)
                    cmd.Parameters.AddWithValue("@ccAmalyatFaktor", CLng(gr.Cells("ccAmalyatFaktor").Value))
                    cn.Open()
                    cmd.ExecuteNonQuery()
                End Using
            End Using

            LoadMandeh()             ' Label8
            LoadPardakhti()          ' گرید پایین
            LoadFaktorMandehDar()    ' گرید فاکتورها

            e.Handled = True
        Catch ex As Exception
            MsgBox("خطا در حذف: " & ex.Message, MsgBoxStyle.Critical Or MsgBoxStyle.MsgBoxRtlReading, "خطا")
        End Try
    End Sub
    Private Sub GoNextFromMablagh()
        If GroupBox3.Visible Then
            mskSeriAdadi.Focus()
        Else
            btnNewRecord.Focus()
        End If
    End Sub

    Private Sub txtMablagh_KeyDown(ByVal sender As Object, ByVal e As KeyEventArgs) Handles txtMablagh.KeyDown
        If e.KeyCode = Keys.Tab Then
            e.Handled = True
            e.SuppressKeyPress = True
            GoNextFromMablagh()
        End If
    End Sub

    Private Sub txtMablagh_PreviewKeyDown(ByVal sender As Object, ByVal e As PreviewKeyDownEventArgs) Handles txtMablagh.PreviewKeyDown
        If e.KeyCode = Keys.Tab AndAlso Not e.Shift Then
            e.IsInputKey = True          ' جلوگیری از Tab پیش‌فرض
            GoNextFromMablagh()
        End If
    End Sub
    Private Sub chkElectronic_PreviewKeyDown(ByVal sender As Object, ByVal e As PreviewKeyDownEventArgs) Handles chkElectronic.PreviewKeyDown
        If e.KeyCode = Keys.Tab AndAlso Not e.Shift Then
            e.IsInputKey = True
            btnNewRecord.Focus()
        End If
    End Sub

    Private Sub chkElectronic_KeyDown(ByVal sender As Object, ByVal e As KeyEventArgs) Handles chkElectronic.KeyDown
        If e.KeyCode = Keys.Tab Then
            e.Handled = True
            e.SuppressKeyPress = True
            btnNewRecord.Focus()
        End If
    End Sub
    Private Sub btnEdit_Click(sender As Object, e As EventArgs) Handles btnEdit.Click
        If _codeAmalyat = 0 OrElse Not _editMode Then Return
        If Not IsValidForm("All") Then Return

        Try

            ' ' ---- چک سند حسابداری ----
            ' Dim dtSanad As DataTable = ExecSP("[Treasury].[spVosolFaktor_DaryaftKoli_CheckSanad]",
            '                       New SqlParameter("@CodeAmalyat", _codeAmalyat))
            ' If dtSanad.Rows.Count > 0 AndAlso CInt(dtSanad.Rows(0)("HasSanad")) = 1 Then
            '     If MsgBox("این دریافتی سند حسابداری دارد. آیا مایل هستید سند حذف شود؟",
            '   MsgBoxStyle.YesNo Or MsgBoxStyle.Question Or MsgBoxStyle.MsgBoxRtlReading, "تایید") = MsgBoxResult.No Then
            '         ExitEditMode()
            '         Return
            '     End If
            '     ExecSP("[Treasury].[spVosolFaktor_DaryaftKoli_DeleteSanad]",
            'New SqlParameter("@CodeAmalyat", _codeAmalyat))
            ' End If



            Dim dt As DataTable = ExecSP("[Treasury].[spVosolFaktor_DaryaftKoli_CheckTakhsis]",
                                     New SqlParameter("@CodeAmalyat", _codeAmalyat))
            Dim tedad As Integer = 0
            If dt.Rows.Count > 0 Then tedad = CInt(dt.Rows(0)("TedadTakhsis"))

            If tedad > 0 Then
                If MsgBox("این دریافتی به فاکتور وصل است. آیا مایل هستید موارد تخصیص داده شده به فاکتور حذف شود؟",
                      MsgBoxStyle.YesNo Or MsgBoxStyle.Question Or MsgBoxStyle.MsgBoxRtlReading, "تایید") = MsgBoxResult.No Then

                    ExitEditMode()
                    Return
                End If
                ExecSP("[Treasury].[spVosolFaktor_DaryaftKoli_DeleteAllTakhsis]",
                   New SqlParameter("@CodeAmalyat", _codeAmalyat))
            End If
        Catch ex As Exception
            MsgBox("خطا: " & ex.Message, MsgBoxStyle.Critical Or MsgBoxStyle.MsgBoxRtlReading, "خطا")
            Return
        End Try

        If SaveEdit() Then ExitEditMode()
    End Sub

    Private Sub ExitEditMode()

        _editMode = True
        GroupBox1.Enabled = True            ' همه‌ی فیلدها فعال
        cmbsNoeSanad.Enabled = False        ' نوع دریافتی قفل
        txtCodeMoshtaryF.Enabled = False    ' مشتری قفل
        btnNewRecord.Enabled = False
        btnEdit.Text = " ویرایش"
        btnEdit.Enabled = True



        LoadDaryaftiInfo()          ' برگرداندن مقادیر اصلی روی فرم (در حالت «خیر» تغییرات کاربر لغو شود)
        'txtCodeMoshtaryF.Tag = txtCodeMoshtaryF.Tag
        LoadMandeh()                ' btnTasvieh را بر اساس مانده فعال می‌کند
        LoadPardakhti()
        LoadFaktorMandehDar()
    End Sub
    'Private Sub btnEdit_Click(sender As Object, e As EventArgs) Handles btnEdit.Click
    '    If _codeAmalyat = 0 OrElse Not _editMode Then Return
    '    If Not IsValidForm("All") Then Return

    '    Try
    '        Dim dt As DataTable = ExecSP("[Treasury].[spVosolFaktor_DaryaftKoli_CheckTakhsis]",
    '                                 New SqlParameter("@CodeAmalyat", _codeAmalyat))
    '        Dim tedad As Integer = 0
    '        If dt.Rows.Count > 0 Then tedad = CInt(dt.Rows(0)("TedadTakhsis"))

    '        If tedad > 0 Then
    '            If MsgBox("این دریافتی به فاکتور وصل است. آیا مایل هستید موارد تخصیص داده شده به فاکتور حذف شود؟",
    '                  MsgBoxStyle.YesNo Or MsgBoxStyle.Question Or MsgBoxStyle.MsgBoxRtlReading, "تایید") = MsgBoxResult.No Then
    '                Return
    '            End If
    '            ExecSP("[Treasury].[spVosolFaktor_DaryaftKoli_DeleteAllTakhsis]",
    '               New SqlParameter("@CodeAmalyat", _codeAmalyat))
    '        End If
    '    Catch ex As Exception
    '        MsgBox("خطا: " & ex.Message, MsgBoxStyle.Critical Or MsgBoxStyle.MsgBoxRtlReading, "خطا")
    '        Return
    '    End Try

    '    SaveEdit()
    'End Sub
    'Private Sub btnEdit_Click(sender As Object, e As EventArgs) Handles btnEdit.Click
    '    If _codeAmalyat = 0 Then Return

    '    ' ---- مرحله‌ی دوم: ذخیره‌ی ویرایش ----
    '    If _editMode Then
    '        If Not IsValidForm("All") Then Return
    '        SaveEdit()
    '        Return
    '    End If

    '    ' ---- مرحله‌ی اول: ورود به مد ویرایش ----
    '    Try
    '        Dim dt As DataTable = ExecSP("[Treasury].[spVosolFaktor_DaryaftKoli_CheckTakhsis]",
    '                                 New SqlParameter("@CodeAmalyat", _codeAmalyat))
    '        Dim tedad As Integer = 0
    '        If dt.Rows.Count > 0 Then tedad = CInt(dt.Rows(0)("TedadTakhsis"))

    '        If tedad > 0 Then
    '            If MsgBox("این دریافتی به فاکتور وصل است. آیا مایل هستید موارد تخصیص داده شده به فاکتور حذف شود؟",
    '                  MsgBoxStyle.YesNo Or MsgBoxStyle.Question Or MsgBoxStyle.MsgBoxRtlReading, "تایید") = MsgBoxResult.No Then
    '                Return
    '            End If
    '            ExecSP("[Treasury].[spVosolFaktor_DaryaftKoli_DeleteAllTakhsis]",
    '               New SqlParameter("@CodeAmalyat", _codeAmalyat))
    '        End If

    '        _editMode = True
    '        GroupBox1.Enabled = True
    '        cmbsNoeSanad.Enabled = False
    '        txtCodeMoshtaryF.Enabled = False
    '        btnEdit.Text = "ثبت ویرایش"
    '        btnTasvieh.Enabled = False

    '        LoadMandeh()
    '        LoadPardakhti()
    '        LoadFaktorMandehDar()
    '        btnTasvieh.Enabled = False      ' LoadMandeh ممکنه فعالش کرده باشه
    '    Catch ex As Exception
    '        MsgBox("خطا: " & ex.Message, MsgBoxStyle.Critical Or MsgBoxStyle.MsgBoxRtlReading, "خطا")
    '    End Try
    'End Sub
    Private Function SaveEdit() As Boolean
        Dim noeCode As Integer = CInt(cmbsNoeSanad.SelectedValue)
        Try
            Using cn As New SqlConnection(ConnectionString)
                Using cmd As New SqlCommand("[Treasury].[spVosolFaktor_DaryaftKoli_Update]", cn)
                    cmd.CommandType = CommandType.StoredProcedure
                    cmd.Parameters.AddWithValue("@CodeAmalyat", _codeAmalyat)

                    If noeCode = 65 Then
                        cmd.Parameters.AddWithValue("@ccShomarehHesab", CInt(cmbShomarehHesab_B.SelectedValue))
                    Else
                        cmd.Parameters.AddWithValue("@ccShomarehHesab", CInt(cmbShomarehHesab_S.SelectedValue))
                    End If

                    Dim codeFard As Integer = 0
                    If Not IsNothing(cmbFard.SelectedValue) AndAlso Not IsDBNull(cmbFard.SelectedValue) Then
                        codeFard = CInt(cmbFard.SelectedValue)
                    End If
                    cmd.Parameters.AddWithValue("@CodeFard", codeFard)

                    cmd.Parameters.AddWithValue("@TarikhDP", mskTarikhDP.Text)
                    cmd.Parameters.AddWithValue("@TarikhSanad", mskTarikhSanad.Text)
                    cmd.Parameters.AddWithValue("@Mablagh", CLng(txtMablagh.Text.Replace(",", "")))
                    cmd.Parameters.AddWithValue("@Sharh", txtTozihat.Text)

                    Dim bankVal As Integer = 0
                    Dim shSanad As String = "", shHesab As String = "", shobeh As String = ""
                    Dim codeShobeh As String = "", seri As String = "", sayadi As String = ""
                    Dim isElec As Integer = 0

                    If noeCode = 64 Then
                        If Not IsNothing(cmbBankSanad.SelectedValue) AndAlso Not IsDBNull(cmbBankSanad.SelectedValue) Then
                            bankVal = CInt(cmbBankSanad.SelectedValue)
                        End If
                        shSanad = txtShomarehSanad.Text
                        shHesab = txtShomarehHesabSanad.Text
                        shobeh = txtShobehSanad.Text
                        codeShobeh = txtCodeShobehSanad.Text
                        seri = mskSeriAdadi.Text
                        sayadi = txtSayadi.Text
                        If chkElectronic.Checked Then isElec = 1
                    End If

                    cmd.Parameters.AddWithValue("@ShomarehSanad", shSanad)
                    cmd.Parameters.AddWithValue("@sBankSanad", bankVal)
                    cmd.Parameters.AddWithValue("@ShomarehHesabSanad", shHesab)
                    cmd.Parameters.AddWithValue("@ShobehSanad", shobeh)
                    cmd.Parameters.AddWithValue("@CodeShobehSanad", codeShobeh)
                    cmd.Parameters.AddWithValue("@SeriAdadi", seri)
                    cmd.Parameters.AddWithValue("@ShomarehSayadi", sayadi)
                    cmd.Parameters.AddWithValue("@IsElectronic", isElec)
                    cmd.Parameters.AddWithValue("@IsKartKhan", IIf(chkKartKhan.Checked, 1, 0))
                    cn.Open()
                    cmd.ExecuteNonQuery()
                End Using
            End Using
        Catch ex As Exception
            MsgBox("خطا در ویرایش: " & ex.Message, MsgBoxStyle.Critical Or MsgBoxStyle.MsgBoxRtlReading, "خطا")
            Return False
        End Try

        MsgBox("ویرایش انجام شد.", MsgBoxStyle.Information Or MsgBoxStyle.MsgBoxRtlReading, "پیام")
        Return True
    End Function

    Private Sub txtSearchBank_TextChanged(sender As Object, e As EventArgs) Handles txtSearchBank.TextChanged
        If dsForm.Tables.Contains("ComboBank") Then

            If cmbBankSanad.DataSource Is dsForm.Tables("ComboBank").DefaultView Then

                Dim txt As String = txtSearchBank.Text.Trim() _
                    .Replace(ChrW(&H64A), ChrW(&H6CC)) _
                    .Replace(ChrW(&H649), ChrW(&H6CC)) _
                    .Replace(ChrW(&H643), ChrW(&H6A9)) _
                    .Replace("'", "''")

                dsForm.Tables("ComboBank").DefaultView.Sort = "Code"
                If txt = "" Then
                    dsForm.Tables("ComboBank").DefaultView.RowFilter = ""
                Else
                    dsForm.Tables("ComboBank").DefaultView.RowFilter = "Sharh Like '%" & txt & "%'"
                End If


            End If

        End If

        If txtSearchBank.Text = "" Then
            cmbBankSanad.SelectedIndex = -1
        End If
    End Sub
End Class