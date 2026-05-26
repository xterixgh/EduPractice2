using CommunityToolkit.Mvvm.ComponentModel;
using EduPractice2.Models;
using EduPractice2.Services;
using System;

namespace EduPractice2.ViewModels;

public partial class PrintReportViewModel : ViewModelBase
{
    public string Title { get; }
    public string ReportText { get; }
    public Action BackAction { get; }

    public PrintReportViewModel(User user, Role role, DatabaseService db, string title, string reportText, Action back)
        : base(user, role, db)
    {
        Title = title;
        ReportText = reportText;
        BackAction = back;
    }
}
