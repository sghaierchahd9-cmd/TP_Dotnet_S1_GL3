using System;
using System.ComponentModel.DataAnnotations;

namespace tp.Models.ViewModels;

public class CustomerItemViewModel
{ public int id {get ; set; }
[Required, StringLength(100)]
 public String Name {get;set;}
 [EmailAddress]
 public String Email {get ; set; }
 public String MemberShipName {get;set;}
 
 public int DiscountPercent { get; set; }



}
