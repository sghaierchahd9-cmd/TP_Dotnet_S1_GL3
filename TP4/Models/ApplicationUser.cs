using System;
using Microsoft.AspNetCore.Identity;

namespace tp.Models;

public class ApplicationUser : IdentityUser
{
  public string City { get; set; } = string.Empty;

 public int? CustomerId { get; set; }
}
