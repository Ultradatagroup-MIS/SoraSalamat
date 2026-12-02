Imports System.Data.SqlClient
Imports Janus.Windows.GridEX

Public Class frmDaryaftiList
    Public SelectedCodeAmalyat As Long = 0
    Public SelectedccMoshtary As Long = 0      ' فقط اگه SP لیست این ستون رو برگردونه

    Private _dtList As DataTable

    Private Sub frmDaryaftiList_Load(ByVal sender As Object, ByVal e As EventArgs) Handles MyBase.Load
        ' پیش‌فرض: تاریخ امروز برای هر دو
        mskAzTarikh.Text = TarikhEmrooz.Replace("/", "")
        mskTaTarikh.Text = TarikhEmrooz.Replace("/", "")
        SetGridList()
        LoadList()
    End Sub

    Private Sub btnSearch_Click(ByVal sender As Object, ByVal e As EventArgs) Handles btnSearch.Click
        LoadList()
    End Sub



    Private Function IsValidDates() As Boolean
        If mskAzTarikh.Text.Trim().Length = 0 OrElse Not objTarikh.IsShDate(mskAzTarikh.Text) Then
            MsgBox("از تاریخ را به‌درستی وارد کنید.", MsgBoxStyle.Exclamation Or MsgBoxStyle.MsgBoxRtlReading, "پیام")
            mskAzTarikh.Focus()
            Return False
        End If
        If mskTaTarikh.Text.Trim().Length = 0 OrElse Not objTarikh.IsShDate(mskTaTarikh.Text) Then
            MsgBox("تا تاریخ را به‌درستی وارد کنید.", MsgBoxStyle.Exclamation Or MsgBoxStyle.MsgBoxRtlReading, "پیام")
            mskTaTarikh.Focus()
            Return False
        End If
        If mskAzTarikh.Text > mskTaTarikh.Text Then
            MsgBox("از تاریخ نمی‌تواند بعد از تا تاریخ باشد.", MsgBoxStyle.Exclamation Or MsgBoxStyle.MsgBoxRtlReading, "پیام")
            mskAzTarikh.Focus()
            Return False
        End If
        Return True
    End Function

    Private Sub LoadList()
        If Not IsValidDates() Then Return

        Try
            _dtList = New DataTable("tblDaryafti")
            Using cn As New SqlConnection(ConnectionString)
                ' TODO: اسم SP لیست دریافتی‌ها
                Using cmd As New SqlCommand("[Treasury].[spVosolFaktor_DaryaftKoli_List]", cn)
                    cmd.CommandType = CommandType.StoredProcedure
                    cmd.Parameters.AddWithValue("@CodeMahal", CodeMahalFaal)
                    cmd.Parameters.AddWithValue("@CodeDoreh", CodeDoreh)
                    cmd.Parameters.AddWithValue("@AzTarikh", mskAzTarikh.Text)
                    cmd.Parameters.AddWithValue("@TaTarikh", mskTaTarikh.Text)
                    Using da As New SqlDataAdapter(cmd)
                        da.Fill(_dtList)
                    End Using
                End Using
            End Using

            GridEXList.DataSource = _dtList

        Catch ex As Exception
            MsgBox("خطا در بارگذاری لیست دریافتی‌ها: " & ex.Message,
                   MsgBoxStyle.Critical Or MsgBoxStyle.MsgBoxRtlReading, "خطا")
        End Try
    End Sub

    Private Sub SetGridList()
        Dim col As GridEXColumn


        If GridEXList.RootTable Is Nothing Then
            GridEXList.RootTable = New GridEXTable()
        End If
        With GridEXList
            .RootTable.Columns.Clear()
            .AllowEdit = InheritableBoolean.False
            .AllowAddNew = InheritableBoolean.False
            .AllowDelete = InheritableBoolean.False
            .RightToLeft = Windows.Forms.RightToLeft.Yes
            .GroupByBoxVisible = False
        End With

        ' TODO: ستون‌ها را با خروجی واقعی SP هماهنگ کنید
        col = GridEXList.RootTable.Columns.Add("CodeAmalyat", ColumnType.Text)
        col.Caption = "شناسه"
        col.DataMember = "CodeAmalyat"
        col.Width = 100
        col.EditType = EditType.NoEdit

        col = GridEXList.RootTable.Columns.Add("TarikhDP", ColumnType.Text)
        col.Caption = "تاریخ دریافت"
        col.DataMember = "TarikhDP"
        col.Width = 100
        col.EditType = EditType.NoEdit

        col = GridEXList.RootTable.Columns.Add("NoeDaryafti", ColumnType.Text)
        col.Caption = "نوع دریافتی"
        col.DataMember = "NoeDaryafti"
        col.Width = 200
        col.EditType = EditType.NoEdit

        col = GridEXList.RootTable.Columns.Add("NameMoshtary", ColumnType.Text)
        col.Caption = "مشتری"
        col.DataMember = "NameMoshtary"
        col.Width = 250
        col.EditType = EditType.NoEdit

        col = GridEXList.RootTable.Columns.Add("Mablagh", ColumnType.Text)
        col.Caption = "مبلغ"
        col.DataMember = "Mablagh"
        col.Width = 110
        col.EditType = EditType.NoEdit
        col.FormatString = "#,##0"
        col.TextAlignment = TextAlignment.Center

        col = GridEXList.RootTable.Columns.Add("Mandeh", ColumnType.Text)
        col.Caption = "مانده تخصیص‌نیافته"
        col.DataMember = "Mandeh"
        col.Width = 120
        col.EditType = EditType.NoEdit
        col.FormatString = "#,##0"
        col.TextAlignment = TextAlignment.Center


        col = GridEXList.RootTable.Columns.Add("ccMoshtary", ColumnType.Text)
        col.DataMember = "ccMoshtary"
        col.Visible = False
    End Sub
    Private Sub GridEXList_DoubleClick(ByVal sender As Object, ByVal e As EventArgs) Handles GridEXList.DoubleClick
        If GridEXList.Row < 0 Then Return
        Dim gr As GridEXRow = GridEXList.GetRow()
        If gr Is Nothing OrElse gr.RowType <> RowType.Record Then Return

        SelectedCodeAmalyat = CLng(gr.Cells("CodeAmalyat").Value)
        SelectedccMoshtary = CLng(gr.Cells("ccMoshtary").Value)

        Me.DialogResult = Windows.Forms.DialogResult.OK
        Me.Close()
    End Sub
End Class