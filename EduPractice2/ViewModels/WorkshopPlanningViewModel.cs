using EduPractice2.Models;
using EduPractice2.Services;
using System;

namespace EduPractice2.ViewModels;

public class WorkshopPlanningViewModel : ViewModelBase
{
    public Action BackAction { get; }

    public WorkshopPlanningViewModel(User user, Role role, DatabaseService db, Action back)
        : base(user, role, db) => BackAction = back;
}
